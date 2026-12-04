using LUC.StudentPortal.Data;

namespace LUC.StudentPortal.Models;

public record SyncIssueRow(
    Guid Id,
    string StudentName,
    string ProgrammeCode,
    SubmissionStatus Status,
    int AttemptCount,
    DateTime CreatedAtUtc,
    DateTime? NextRetryAtUtc,
    string? LastError);

public record SyncIssuesViewModel(
    IReadOnlyDictionary<SubmissionStatus, int> Counts,
    IReadOnlyList<SyncIssueRow> Rows);

public record AttemptRow(
    DateTime AttemptedAtUtc,
    string Operation,
    string Outcome,
    int? HttpStatus,
    long DurationMs,
    string? ErrorSummary);

public record SubmissionDetailViewModel(
    Guid Id,
    string StudentName,
    IdDocumentType DocumentType,
    string MaskedIdNumber,
    string ProgrammeCode,
    Intake Intake,
    string AcademicYear,
    SubmissionStatus Status,
    int AttemptCount,
    DateTime CreatedAtUtc,
    DateTime? NextRetryAtUtc,
    string? StudentNumber,
    string? LastError,
    IReadOnlyList<AttemptRow> Attempts);