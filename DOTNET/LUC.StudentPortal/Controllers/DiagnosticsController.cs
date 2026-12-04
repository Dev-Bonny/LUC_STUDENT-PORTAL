using LUC.StudentPortal.Data;
using LUC.StudentPortal.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LUC.StudentPortal.Services;

namespace LUC.StudentPortal.Controllers;

// TEMPORARY test tool for Milestone 6. Admin only, Development only.
// Delete this file at the end of Step 4.
[Authorize(Roles = AppRoles.Admin)]
public class DiagnosticsController : Controller
{
    private readonly IBusinessCentralClient _businessCentral;
    private readonly IWebHostEnvironment _environment;

    public DiagnosticsController(IBusinessCentralClient businessCentral, IWebHostEnvironment environment)
    {
        _businessCentral = businessCentral;
        _environment = environment;
    }

    // /Diagnostics/Lookup?id=<submission guid>
    [HttpGet]
    public async Task<IActionResult> Lookup(Guid id, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var result = await _businessCentral.FindStudentBySubmissionAsync(id, cancellationToken);
        return Content(Format(result), "text/plain");
    }

    // /Diagnostics/CreateSample  or  /Diagnostics/CreateSample?idNumber=12345678
    [HttpGet]
    public async Task<IActionResult> CreateSample(string? idNumber, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var sample = new RegistrationSubmission
        {
            FirstName = "Diagnostic",
            LastName = "Sample",
            DateOfBirth = new DateOnly(2005, 2, 14),
            NationalityCode = "KEN",
            IdDocumentType = IdDocumentType.NationalID,
            IdNumber = string.IsNullOrWhiteSpace(idNumber)
                ? Random.Shared.Next(10_000_000, 99_999_999).ToString()
                : idNumber,
            Email = "diagnostics@example.com",
            PhoneNumber = "+254712345678",
            ProgrammeCode = "BSC-CS",
            Intake = Intake.September,
            AcademicYear = "2026/2027",
            StudyMode = StudyMode.FullTime
        };

        var result = await _businessCentral.CreateStudentAsync(sample, cancellationToken);
        return Content($"Submission ID: {sample.Id}\nID number used: {sample.IdNumber}\n{Format(result)}", "text/plain");
    }

        // /Diagnostics/Sync?id=<submission guid>
    [HttpGet]
    public async Task<IActionResult> Sync(
        Guid id, [FromServices] ISubmissionSyncService sync, CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        await sync.SyncAsync(id, cancellationToken);
        return Content("Sync attempt finished. Check the submission's status in the database.", "text/plain");
    }

    private static string Format(BcResult<BcStudent> result) =>
        string.Join('\n',
            $"Outcome: {result.Outcome}",
            $"HTTP status: {result.HttpStatus?.ToString() ?? "none"}",
            $"Student number: {result.Value?.StudentNumber ?? "-"}",
            $"BC id: {result.Value?.Id.ToString() ?? "-"}",
            $"BC status: {result.Value?.Status ?? "-"}",
            $"Error: {result.Error ?? "-"}");
}