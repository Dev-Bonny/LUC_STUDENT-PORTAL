namespace LUC.StudentPortal.Integration;

public record BcConnectionStatus(bool Ok, int? HttpStatus, string Message, long ElapsedMs);

public interface IBusinessCentralClient
{
    Task<BcConnectionStatus> CheckConnectionAsync(CancellationToken cancellationToken = default);
}