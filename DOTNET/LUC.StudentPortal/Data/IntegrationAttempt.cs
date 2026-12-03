namespace LUC.StudentPortal.Data;

// One row per call made to Business Central.
public class IntegrationAttempt
{
    public long Id { get; set; }

    public Guid SubmissionId { get; set; }
    public RegistrationSubmission? Submission { get; set; }

    public DateTime AttemptedAtUtc { get; set; } = DateTime.UtcNow;

    // "Lookup" or "Create"
    public string Operation { get; set; } = string.Empty;

    // Success, NotFound, TemporaryFailure or PermanentFailure
    public string Outcome { get; set; } = string.Empty;

    public int? HttpStatus { get; set; }

    // Short, sanitised summary. For administrators only; never shown to students.
    public string? ErrorSummary { get; set; }

    public long DurationMs { get; set; }
}