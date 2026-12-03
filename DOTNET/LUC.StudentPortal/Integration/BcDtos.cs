using LUC.StudentPortal.Data;

namespace LUC.StudentPortal.Integration;

// Body of POST .../students. Property names become the JSON names (camelCase)
// and must match the field names on the LUC Student API page.
public record BcStudentRequest
{
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public Gender? Gender { get; init; }
    public string NationalityCode { get; init; } = string.Empty;
    public IdDocumentType IdDocumentType { get; init; }
    public string IdNumber { get; init; } = string.Empty;
    public string EmailAddress { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public string? PostalAddress { get; init; }
    public string ProgrammeCode { get; init; } = string.Empty;
    public Intake Intake { get; init; }
    public string AdmissionAcademicYear { get; init; } = string.Empty;
    public StudyMode StudyMode { get; init; }
    public string? AdmissionReference { get; init; }
    public Guid PortalSubmissionId { get; init; }
    public DateTime SubmittedOn { get; init; }
}

// The parts of a student record the portal needs back.
public record BcStudent
{
    public Guid Id { get; init; }
    public string StudentNumber { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public Guid? PortalSubmissionId { get; init; }
}

public record BcProgramme
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Department { get; init; }
    public string? Faculty { get; init; }
    public bool OpenForRegistration { get; init; }
}

public record BcCountry
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

// OData wraps lists as { "value": [ ... ] }
public record BcList<T>
{
    public List<T> Value { get; init; } = new();
}

public record BcErrorEnvelope(BcErrorBody? Error);

public record BcErrorBody(string? Code, string? Message);