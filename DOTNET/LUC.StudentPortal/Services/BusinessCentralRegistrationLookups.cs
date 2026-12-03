using LUC.StudentPortal.Integration;
using Microsoft.Extensions.Caching.Memory;

namespace LUC.StudentPortal.Services;

public class BusinessCentralRegistrationLookups : IRegistrationLookups
{
    private static readonly TimeSpan FreshFor = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(1);

    private readonly IBusinessCentralClient _businessCentral;
    private readonly IMemoryCache _cache;
    private readonly ILogger<BusinessCentralRegistrationLookups> _logger;

    public BusinessCentralRegistrationLookups(
        IBusinessCentralClient businessCentral,
        IMemoryCache cache,
        ILogger<BusinessCentralRegistrationLookups> logger)
    {
        _businessCentral = businessCentral;
        _cache = cache;
        _logger = logger;
    }

    public Task<IReadOnlyList<LookupItem>> GetProgrammesAsync(CancellationToken cancellationToken = default) =>
        GetAsync("programmes", LoadProgrammesAsync, cancellationToken);

    public Task<IReadOnlyList<LookupItem>> GetCountriesAsync(CancellationToken cancellationToken = default) =>
        GetAsync("countries", LoadCountriesAsync, cancellationToken);

    private async Task<IReadOnlyList<LookupItem>?> LoadProgrammesAsync(CancellationToken cancellationToken)
    {
        var result = await _businessCentral.GetOpenProgrammesAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Could not load programmes from Business Central: {Error}", result.Error);
            return null;
        }
        return result.Value!
            .OrderBy(p => p.Name)
            .Select(p => new LookupItem(p.Code, p.Name))
            .ToList();
    }

    private async Task<IReadOnlyList<LookupItem>?> LoadCountriesAsync(CancellationToken cancellationToken)
    {
        var result = await _businessCentral.GetCountriesAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Could not load countries from Business Central: {Error}", result.Error);
            return null;
        }
        return result.Value!
            .OrderBy(c => c.Name)
            .Select(c => new LookupItem(c.Code, c.Name))
            .ToList();
    }

    private async Task<IReadOnlyList<LookupItem>> GetAsync(
        string name,
        Func<CancellationToken, Task<IReadOnlyList<LookupItem>?>> load,
        CancellationToken cancellationToken)
    {
        var freshKey = $"lookup:{name}:fresh";
        var staleKey = $"lookup:{name}:last-known-good";

        if (_cache.TryGetValue(freshKey, out IReadOnlyList<LookupItem>? fresh) && fresh is not null)
            return fresh;

        var loaded = await load(cancellationToken);
        if (loaded is not null)
        {
            _cache.Set(freshKey, loaded, FreshFor);
            _cache.Set(staleKey, loaded);
            return loaded;
        }

        if (_cache.TryGetValue(staleKey, out IReadOnlyList<LookupItem>? stale) && stale is not null)
        {
            _logger.LogWarning("Using the last known {Lookup} list because Business Central is unavailable.", name);
            _cache.Set(freshKey, stale, RetryAfterFailure);
            return stale;
        }

        throw new LookupUnavailableException($"The {name} list is not available right now.");
    }
}