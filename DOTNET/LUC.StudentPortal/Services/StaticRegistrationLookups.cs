namespace LUC.StudentPortal.Services;

// Temporary implementation with fixed lists. Milestone 6 replaces it with one
// that reads the lists from Business Central; nothing that uses
// IRegistrationLookups has to change.
public class StaticRegistrationLookups : IRegistrationLookups
{
    private static readonly IReadOnlyList<LookupItem> Programmes =
    [
        new("BSC-CS", "Bachelor of Science in Computer Science"),
        new("BCOM", "Bachelor of Commerce")
    ];

    private static readonly IReadOnlyList<LookupItem> Countries =
    [
        new("KEN", "Kenya"),
        new("UGA", "Uganda"),
        new("TZA", "Tanzania"),
        new("RWA", "Rwanda")
    ];

    public Task<IReadOnlyList<LookupItem>> GetProgrammesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Programmes);

    public Task<IReadOnlyList<LookupItem>> GetCountriesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Countries);
}