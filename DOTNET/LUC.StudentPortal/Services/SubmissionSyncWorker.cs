using LUC.StudentPortal.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LUC.StudentPortal.Services;

public class SubmissionSyncWorker : BackgroundService
{
    // A submission that has been waiting this long without a first attempt was missed.
    // The delay keeps the worker away from a quick attempt still running in a request.
    private static readonly TimeSpan MissedAfter = TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SyncWorkerOptions _options;
    private readonly ILogger<SubmissionSyncWorker> _logger;

    public SubmissionSyncWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<SyncWorkerOptions> options,
        ILogger<SubmissionSyncWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Sync worker is disabled by configuration.");
            return;
        }

        _logger.LogInformation("Sync worker started; checking every {Seconds} seconds.", _options.IntervalSeconds);

        try
        {
            // Let the app finish starting before the first pass.
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RunPassAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Sync worker pass failed; it will try again on the next pass.");
                }

                await Task.Delay(TimeSpan.FromSeconds(_options.IntervalSeconds), stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The app is shutting down.
        }

        _logger.LogInformation("Sync worker stopped.");
    }

    private async Task RunPassAsync(CancellationToken cancellationToken)
    {
        var ids = await FindWorkAsync(cancellationToken);
        if (ids.Count == 0)
            return;

        _logger.LogInformation("Sync worker found {Count} submission(s) to process.", ids.Count);

        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sync = scope.ServiceProvider.GetRequiredService<ISubmissionSyncService>();
                await sync.SyncAsync(id, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Sync worker failed on submission {SubmissionId}; moving on.", id);
            }
        }
    }

    private async Task<List<Guid>> FindWorkAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var now = DateTime.UtcNow;
        var stuckBefore = now.AddMinutes(-_options.StuckAfterMinutes);
        var missedBefore = now - MissedAfter;

        // 1. Recovery. A row left in Syncing for this long was abandoned by a crash.
        //    If it has no attempts left, it fails; otherwise it becomes due again.
        var failed = await db.RegistrationSubmissions
            .Where(s => s.Status == SubmissionStatus.Syncing
                     && s.UpdatedAtUtc < stuckBefore
                     && s.AttemptCount >= RetryPolicy.MaxAttempts)
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, SubmissionStatus.Failed)
                .SetProperty(s => s.NextRetryAtUtc, (DateTime?)null)
                .SetProperty(s => s.LastError, "An attempt did not finish and no retries are left.")
                .SetProperty(s => s.UpdatedAtUtc, now),
                cancellationToken);

        var recovered = await db.RegistrationSubmissions
            .Where(s => s.Status == SubmissionStatus.Syncing && s.UpdatedAtUtc < stuckBefore)
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, SubmissionStatus.RetryPending)
                .SetProperty(s => s.NextRetryAtUtc, (DateTime?)now)
                .SetProperty(s => s.LastError, "An attempt did not finish; it will be retried.")
                .SetProperty(s => s.UpdatedAtUtc, now),
                cancellationToken);

        if (failed + recovered > 0)
            _logger.LogWarning("Sync worker recovered stuck submissions: {Failed} failed, {Recovered} made due again.",
                failed, recovered);

        // 2. Work: due retries, and submissions nobody has attempted yet.
        return await db.RegistrationSubmissions
            .Where(s => (s.Status == SubmissionStatus.RetryPending && s.NextRetryAtUtc <= now)
                     || (s.Status == SubmissionStatus.Submitted && s.CreatedAtUtc < missedBefore))
            .OrderBy(s => s.CreatedAtUtc)
            .Select(s => s.Id)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);
    }
}