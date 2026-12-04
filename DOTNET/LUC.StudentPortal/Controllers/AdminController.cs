using System.Security.Claims;
using LUC.StudentPortal.Data;
using LUC.StudentPortal.Integration;
using LUC.StudentPortal.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LUC.StudentPortal.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly IBusinessCentralClient _businessCentral;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IBusinessCentralClient businessCentral,
        ApplicationDbContext db,
        ILogger<AdminController> logger)
    {
        _businessCentral = businessCentral;
        _db = db;
        _logger = logger;
    }

    public IActionResult Index() => View();

    public async Task<IActionResult> Integration(CancellationToken cancellationToken) =>
        View(await _businessCentral.CheckConnectionAsync(cancellationToken));

    public async Task<IActionResult> SyncIssues(CancellationToken cancellationToken)
    {
        var grouped = await _db.RegistrationSubmissions
            .AsNoTracking()
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var counts = Enum.GetValues<SubmissionStatus>()
            .ToDictionary(s => s, s => grouped.FirstOrDefault(g => g.Status == s)?.Count ?? 0);

        var rows = await _db.RegistrationSubmissions
            .AsNoTracking()
            .Where(s => s.Status != SubmissionStatus.Synced)
            .OrderBy(s => s.Status == SubmissionStatus.Failed ? 0 : 1)
            .ThenBy(s => s.CreatedAtUtc)
            .Take(200)
            .Select(s => new
            {
                s.Id, s.FirstName, s.LastName, s.ProgrammeCode, s.Status,
                s.AttemptCount, s.CreatedAtUtc, s.NextRetryAtUtc, s.LastError
            })
            .ToListAsync(cancellationToken);

        var model = new SyncIssuesViewModel(
            counts,
            rows.Select(r => new SyncIssueRow(
                r.Id, $"{r.FirstName} {r.LastName}", r.ProgrammeCode, r.Status,
                r.AttemptCount, r.CreatedAtUtc, r.NextRetryAtUtc, r.LastError)).ToList());

        return View(model);
    }

    public async Task<IActionResult> Submission(Guid id, CancellationToken cancellationToken)
    {
        var s = await _db.RegistrationSubmissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (s is null)
            return NotFound();

        var attempts = await _db.IntegrationAttempts
            .AsNoTracking()
            .Where(a => a.SubmissionId == id)
            .OrderBy(a => a.Id)
            .Select(a => new AttemptRow(
                a.AttemptedAtUtc, a.Operation, a.Outcome, a.HttpStatus, a.DurationMs, a.ErrorSummary))
            .ToListAsync(cancellationToken);

        var model = new SubmissionDetailViewModel(
            s.Id, $"{s.FirstName} {s.LastName}", s.IdDocumentType, Mask(s.IdNumber),
            s.ProgrammeCode, s.Intake, s.AcademicYear, s.Status, s.AttemptCount,
            s.CreatedAtUtc, s.NextRetryAtUtc, s.StudentNumber, s.LastError, attempts);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Requeue(Guid id, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        // Matches only a submission that is still Failed, so a double click or a
        // stale page cannot disturb one that has already moved on.
        var changed = await _db.RegistrationSubmissions
            .Where(s => s.Id == id && s.Status == SubmissionStatus.Failed)
            .ExecuteUpdateAsync(set => set
                .SetProperty(s => s.Status, SubmissionStatus.RetryPending)
                .SetProperty(s => s.AttemptCount, 0)
                .SetProperty(s => s.NextRetryAtUtc, (DateTime?)now)
                .SetProperty(s => s.UpdatedAtUtc, now),
                cancellationToken);

        if (changed == 1)
        {
            _logger.LogInformation(
                "Submission {SubmissionId} was sent back to the queue by administrator {AdminId}",
                id, User.FindFirstValue(ClaimTypes.NameIdentifier));
            TempData["Message"] = "Sent back to the queue. The sync worker will pick it up shortly.";
        }
        else
        {
            TempData["Message"] = "Nothing changed: only failed submissions can be sent back to the queue.";
        }

        return RedirectToAction(nameof(Submission), new { id });
    }

    // Shows only the last 3 characters, for example *****012.
    private static string Mask(string value) =>
        value.Length <= 3
            ? new string('*', value.Length)
            : new string('*', value.Length - 3) + value[^3..];
}