using LUC.StudentPortal.Services;

namespace LUC.StudentPortal.Tests.Support;

// Business Central is "down": nothing is available and nothing was ever loaded.
public class UnavailableLookups : IRegistrationLookups
{
    public Task<IReadOnlyList<LookupItem>> GetProgrammesAsync(CancellationToken cancellationToken = default) =>
        throw new LookupUnavailableException("Programmes are not available.");

    public Task<IReadOnlyList<LookupItem>> GetCountriesAsync(CancellationToken cancellationToken = default) =>
        throw new LookupUnavailableException("Countries are not available.");
}

// The normal lists, but a test can run code at a chosen moment. We use it to
// reproduce a double click: a competing request saves between our check and our save.
public class HookedLookups : IRegistrationLookups
{
    private readonly StaticRegistrationLookups _inner = new();

    public Func<Task>? BeforeCountries { get; set; }

    public Task<IReadOnlyList<LookupItem>> GetProgrammesAsync(CancellationToken cancellationToken = default) =>
        _inner.GetProgrammesAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupItem>> GetCountriesAsync(CancellationToken cancellationToken = default)
    {
        if (BeforeCountries is not null)
            await BeforeCountries();

        return await _inner.GetCountriesAsync(cancellationToken);
    }
}