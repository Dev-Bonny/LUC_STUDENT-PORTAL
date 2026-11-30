namespace LUC.StudentPortal.Data;

public class RegistrationSubmission
{
    // The idempotency key: also sent to Business Central as portalSubmissionId.
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    // What the student submitted (a copy of the event, never edited to match BC)
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string NationalityCode { get; set; } = string.Empty;
    public IdDocumentType IdDocumentType { get; set; }
    public string IdNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? PostalAddress { get; set; }
    public string ProgrammeCode { get; set; } = string.Empty;
    public Intake Intake { get; set; }
    public string AcademicYear { get; set; } = string.Empty;
    public StudyMode StudyMode { get; set; }
    public string? AdmissionReference { get; set; }
    public DateTime ConsentGivenAtUtc { get; set; }

    // Synchronisation state (portal-only operational data)
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;
    public Guid? BcSystemId { get; set; }
    public string? StudentNumber { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextRetryAtUtc { get; set; }
    public string? LastError { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}