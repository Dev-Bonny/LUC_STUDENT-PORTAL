namespace LUC.StudentPortal.Services;

public record LookupItem(string Code, string Name);

public interface IRegistrationLookups
{
    Task<IReadOnlyList<LookupItem>> GetProgrammesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LookupItem>> GetCountriesAsync(CancellationToken cancellationToken = default);
}