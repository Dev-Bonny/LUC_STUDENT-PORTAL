using LUC.StudentPortal.Data;
using LUC.StudentPortal.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LUC.StudentPortal.Services;

public class RegistrationService : IRegistrationService
{
    private readonly ApplicationDbContext _db;
    private readonly IRegistrationLookups _lookups;
    private readonly RegistrationOptions _options;
    private readonly ILogger<RegistrationService> _logger;

    public RegistrationService(
        ApplicationDbContext db,
        IRegistrationLookups lookups,
        IOptions<RegistrationOptions> options,
        ILogger<RegistrationService> logger)
    {
        _db = db;
        _lookups = lookups;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<RegistrationResult> SubmitAsync(
        string userId, string email, RegistrationFormViewModel form,
        CancellationToken cancellationToken = default)
    {
        if (await _db.RegistrationSubmissions.AnyAsync(s => s.UserId == userId, cancellationToken))
            return RegistrationResult.Already();

        if (string.IsNullOrWhiteSpace(_options.AcademicYear))
        {
            _logger.LogError("Registration:AcademicYear is not configured.");
            return Fail(null, "Registration is not open at the moment. Please try again later.");
        }

        // The controller validates first, but the service never trusts its caller.
        if (!form.ConsentGiven || form.DateOfBirth is null || form.DocumentType is null
            || form.Intake is null || form.StudyMode is null
            || !PhoneNumbers.TryNormalize(form.PhoneNumber, out var phone))
        {
            return Fail(null, "Some required details are missing or invalid.");
        }

        var errors = new List<RegistrationError>();

        IReadOnlyList<LookupItem> programmes;
        IReadOnlyList<LookupItem> countries;
        try
        {
            programmes = await _lookups.GetProgrammesAsync(cancellationToken);
            countries = await _lookups.GetCountriesAsync(cancellationToken);
        }
        catch (LookupUnavailableException)
        {
            return Fail(null, "Registration is temporarily unavailable. Please try again in a few minutes.");
        }

        if (!programmes.Any(p => p.Code == form.ProgrammeCode))
            errors.Add(new(nameof(form.ProgrammeCode), "Select a programme from the list."));

        if (!countries.Any(c => c.Code == form.NationalityCode))
            errors.Add(new(nameof(form.NationalityCode), "Select a nationality from the list."));

        var documentType = form.DocumentType.Value;
        var idNumber = form.IdNumber.Trim().ToUpperInvariant();
        if (await _db.RegistrationSubmissions.AnyAsync(
                s => s.IdDocumentType == documentType && s.IdNumber == idNumber, cancellationToken))
        {
            errors.Add(new(nameof(form.IdNumber),
                "A registration with this identity document already exists. " +
                "If you believe this is a mistake, contact the registry."));
        }

        if (errors.Count > 0)
            return RegistrationResult.Failed(errors);

        var now = DateTime.UtcNow;
        var submission = new RegistrationSubmission
        {
            UserId = userId,
            FirstName = NameFormatting.ToTitleCase(form.FirstName),
            MiddleName = string.IsNullOrWhiteSpace(form.MiddleName)
                ? null
                : NameFormatting.ToTitleCase(form.MiddleName),
            LastName = NameFormatting.ToTitleCase(form.LastName),
            DateOfBirth = form.DateOfBirth.Value,
            Gender = form.Gender ?? Gender.NotSet,
            NationalityCode = form.NationalityCode,
            IdDocumentType = documentType,
            IdNumber = idNumber,
            Email = email.Trim(),
            PhoneNumber = phone,
            PostalAddress = Clean(form.PostalAddress),
            ProgrammeCode = form.ProgrammeCode,
            Intake = form.Intake.Value,
            AcademicYear = _options.AcademicYear,
            StudyMode = form.StudyMode.Value,
            AdmissionReference = Clean(form.AdmissionReference),
            ConsentGivenAtUtc = now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _db.RegistrationSubmissions.Add(submission);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Most likely a double-click: another request saved this account's
            // submission between our check and our save. The unique index stopped it.
            _db.ChangeTracker.Clear();
            if (await _db.RegistrationSubmissions.AnyAsync(s => s.UserId == userId, cancellationToken))
                return RegistrationResult.Already();
            throw;
        }

        _logger.LogInformation("Registration submission {SubmissionId} saved for user {UserId}",
            submission.Id, userId);

        return RegistrationResult.Success(submission.Id);
    }

    public Task<RegistrationSubmission?> GetForUserAsync(
        string userId, CancellationToken cancellationToken = default) =>
        _db.RegistrationSubmissions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.UserId == userId, cancellationToken);

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static RegistrationResult Fail(string? field, string message) =>
        RegistrationResult.Failed([new RegistrationError(field, message)]);
}