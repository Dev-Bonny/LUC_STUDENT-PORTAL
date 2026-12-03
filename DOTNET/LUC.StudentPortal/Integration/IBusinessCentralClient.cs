using LUC.StudentPortal.Data;

namespace LUC.StudentPortal.Integration;

public record BcConnectionStatus(bool Ok, int? HttpStatus, string Message, long ElapsedMs);

public interface IBusinessCentralClient
{
    Task<BcConnectionStatus> CheckConnectionAsync(CancellationToken cancellationToken = default);

    Task<BcResult<BcStudent>> FindStudentBySubmissionAsync(
        Guid submissionId, CancellationToken cancellationToken = default);

    Task<BcResult<BcStudent>> CreateStudentAsync(
        RegistrationSubmission submission, CancellationToken cancellationToken = default);

    Task<BcResult<List<BcProgramme>>> GetOpenProgrammesAsync(CancellationToken cancellationToken = default);

    Task<BcResult<List<BcCountry>>> GetCountriesAsync(CancellationToken cancellationToken = default);
}