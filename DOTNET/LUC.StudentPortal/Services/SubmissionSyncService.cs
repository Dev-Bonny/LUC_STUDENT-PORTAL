using System.Diagnostics;
using LUC.StudentPortal.Data;
using LUC.StudentPortal.Integration;
using Microsoft.EntityFrameworkCore;

namespace LUC.StudentPortal.Services;

public class SubmissionSyncService : ISubmissionSyncService
{
    private static readonly TimeSpan QuickBudget = TimeSpan.FromSeconds(10);

    private readonly ApplicationDbContext _db;
    private readonly IBusinessCentralClient _businessCentral;
    private readonly ILogger<SubmissionSyncService> _logger;

    public SubmissionSyncService(
        ApplicationDbContext db,
        IBusinessCentralClient businessCentral,
        ILogger<SubmissionSyncService> logger)
    {
        _db = db;
        _businessCentral = businessCentral;
        _logger = logger;
    }

    public async Task TrySyncQuicklyAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(QuickBudget);

        try
        {
            await SyncAsync(submissionId, budget.Token);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation(
                "Quick sync ran out of time for submission {SubmissionId}; it will be retried.", submissionId);
        }
    }

    public async Task SyncAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        // Claim: one statement that succeeds for exactly one caller.
        var claimed = await _db.RegistrationSubmissions
            .Where(s => s.Id == submissionId
                     && (s.Status == SubmissionStatus.Submitted || s.Status == SubmissionStatus.RetryPending))
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, SubmissionStatus.Syncing)
                .SetProperty(s => s.AttemptCount, s => s.AttemptCount + 1)
                .SetProperty(s => s.UpdatedAtUtc, DateTime.UtcNow),
                cancellationToken);

        if (claimed == 0)
        {
            _logger.LogInformation(
                "Submission {SubmissionId} is not waiting to be synced; nothing to do.", submissionId);
            return;
        }

        try
        {
            var submission = await _db.RegistrationSubmissions
                .FirstAsync(s => s.Id == submissionId, cancellationToken);
            await RunAsync(submission, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            await MarkTemporaryAsync(submissionId, "The attempt did not finish in time.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while syncing submission {SubmissionId}", submissionId);
            await MarkTemporaryAsync(submissionId, "Unexpected error during synchronisation.");
        }
    }

    private async Task RunAsync(RegistrationSubmission submission, CancellationToken cancellationToken)
    {
        // 1. Ask first: BC may already hold this submission (an earlier attempt whose answer was lost).
        var lookup = await TimedAsync(submission.Id, "Lookup",
            () => _businessCentral.FindStudentBySubmissionAsync(submission.Id, cancellationToken));

        if (lookup.IsSuccess)
        {
            Adopt(submission, lookup.Value!);
        }
        else if (lookup.Outcome == BcOutcome.NotFound)
        {
            // 2. Not there yet: create it.
            var create = await TimedAsync(submission.Id, "Create",
                () => _businessCentral.CreateStudentAsync(submission, cancellationToken));

            if (create.IsSuccess)
                Adopt(submission, create.Value!);
            else
                Fail(submission, create);
        }
        else
        {
            Fail(submission, lookup);
        }

        // BC has answered, so record the answer even if the caller has gone away.
        submission.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(CancellationToken.None);

        _logger.LogInformation(
            "Submission {SubmissionId} is now {Status} after attempt {Attempt}",
            submission.Id, submission.Status, submission.AttemptCount);
    }

    private async Task<BcResult<BcStudent>> TimedAsync(
        Guid submissionId, string operation, Func<Task<BcResult<BcStudent>>> call)
    {
        var timer = Stopwatch.StartNew();
        var result = await call();
        timer.Stop();

        // Saved together with the submission's new state, in one SaveChanges.
        _db.IntegrationAttempts.Add(new IntegrationAttempt
        {
            SubmissionId = submissionId,
            Operation = operation,
            Outcome = result.Outcome.ToString(),
            HttpStatus = result.HttpStatus,
            ErrorSummary = Truncate(result.Error, 500),
            DurationMs = timer.ElapsedMilliseconds
        });

        return result;
    }

    private static void Adopt(RegistrationSubmission submission, BcStudent student)
    {
        submission.Status = SubmissionStatus.Synced;
        submission.BcSystemId = student.Id;
        submission.StudentNumber = student.StudentNumber;
        submission.NextRetryAtUtc = null;
        submission.LastError = null;
    }

    private static void Fail(RegistrationSubmission submission, BcResult<BcStudent> result)
    {
        var error = result.Error ?? "Unknown error.";

        if (result.Outcome == BcOutcome.PermanentFailure)
        {
            submission.Status = SubmissionStatus.Failed;
            submission.NextRetryAtUtc = null;
            submission.LastError = Truncate(error, 500);
        }
        else
        {
            ApplyTemporaryFailure(submission, error);
        }
    }

    private static void ApplyTemporaryFailure(RegistrationSubmission submission, string error)
    {
        if (RetryPolicy.IsExhausted(submission.AttemptCount))
        {
            submission.Status = SubmissionStatus.Failed;
            submission.NextRetryAtUtc = null;
            submission.LastError = Truncate($"Retries exhausted. {error}", 500);
        }
        else
        {
            submission.Status = SubmissionStatus.RetryPending;
            submission.NextRetryAtUtc = DateTime.UtcNow + RetryPolicy.DelayAfter(submission.AttemptCount);
            submission.LastError = Truncate(error, 500);
        }
    }

    // Used when an attempt was cut short, so a submission is never left in Syncing.
    private async Task MarkTemporaryAsync(Guid submissionId, string error)
    {
        _db.ChangeTracker.Clear();

        var submission = await _db.RegistrationSubmissions
            .FirstOrDefaultAsync(s => s.Id == submissionId, CancellationToken.None);

        if (submission is null || submission.Status != SubmissionStatus.Syncing)
            return;

        ApplyTemporaryFailure(submission, error);
        submission.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(CancellationToken.None);
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];
}