namespace LUC.StudentPortal.Services;

public record RegistrationError(string? Field, string Message);

public class RegistrationResult
{
    public bool Succeeded { get; private init; }
    public bool AlreadySubmitted { get; private init; }
    public Guid? SubmissionId { get; private init; }
    public IReadOnlyList<RegistrationError> Errors { get; private init; } = [];

    public static RegistrationResult Success(Guid submissionId) =>
        new() { Succeeded = true, SubmissionId = submissionId };

    public static RegistrationResult Already() =>
        new() { AlreadySubmitted = true };

    public static RegistrationResult Failed(IEnumerable<RegistrationError> errors) =>
        new() { Errors = errors.ToList() };
}