namespace LUC.StudentPortal.Integration;

public class BusinessCentralOptions
{
    public const string SectionName = "BusinessCentral";

    // For example http://localhost:7048/BC260
    public string BaseUrl { get; set; } = string.Empty;

    public Guid CompanyId { get; set; }

    // Optional. If Username is empty, the identity of the running process is used.
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? Domain { get; set; }

    public int TimeoutSeconds { get; set; } = 30;

    // Credentials must not travel in clear text between machines:
    // http is accepted only for a server on this machine.
    public static bool IsValid(BusinessCentralOptions o) =>
        Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.IsLoopback)
        && o.CompanyId != Guid.Empty
        && o.TimeoutSeconds is > 0 and <= 300;
}