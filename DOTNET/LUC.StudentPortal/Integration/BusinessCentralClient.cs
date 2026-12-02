using System.Diagnostics;
using System.Net;

namespace LUC.StudentPortal.Integration;

public class BusinessCentralClient : IBusinessCentralClient
{
    private readonly HttpClient _http;
    private readonly ILogger<BusinessCentralClient> _logger;

    public BusinessCentralClient(HttpClient http, ILogger<BusinessCentralClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<BcConnectionStatus> CheckConnectionAsync(CancellationToken cancellationToken = default)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            using var response = await _http.GetAsync("programmes?$top=1", cancellationToken);
            timer.Stop();

            if (response.IsSuccessStatusCode)
                return new(true, (int)response.StatusCode, "Connected to Business Central.", timer.ElapsedMilliseconds);

            _logger.LogWarning("Business Central connection check returned HTTP {StatusCode}", (int)response.StatusCode);
            return new(false, (int)response.StatusCode, Describe(response.StatusCode), timer.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Could not reach Business Central");
            return new(false, null,
                "Could not reach Business Central. Check that the server is running and the BaseUrl is correct.",
                timer.ElapsedMilliseconds);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(false, null, "Business Central did not answer in time.", timer.ElapsedMilliseconds);
        }
    }

    private static string Describe(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => "Business Central rejected the portal's credentials.",
        HttpStatusCode.Forbidden => "The portal's Business Central account lacks permission for this call.",
        HttpStatusCode.NotFound => "Endpoint not found. Check BaseUrl and CompanyId, and that the extension is published.",
        _ => $"Business Central answered with HTTP {(int)status}."
    };
}