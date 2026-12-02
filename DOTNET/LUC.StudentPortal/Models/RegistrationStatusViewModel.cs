using LUC.StudentPortal.Data;

namespace LUC.StudentPortal.Models;

// What a student may see about their submission. Deliberately excludes the
// ID number, phone and the technical error text.
public record RegistrationStatusViewModel(
    string FullName,
    string ProgrammeCode,
    Intake Intake,
    string AcademicYear,
    SubmissionStatus Status,
    string? StudentNumber,
    DateTime SubmittedAtUtc,
    DateTime UpdatedAtUtc);