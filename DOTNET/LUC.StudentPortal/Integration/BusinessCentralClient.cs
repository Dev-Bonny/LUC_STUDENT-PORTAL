using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using LUC.StudentPortal.Data;

namespace LUC.StudentPortal.Integration;

public class BusinessCentralClient : IBusinessCentralClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;
    private readonly ILogger<BusinessCentralClient> _logger;

    public BusinessCentralClient(HttpClient http, ILogger<BusinessCentralClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    // ---------- Connection check (Step 1) ----------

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

    // ---------- Students (Step 2) ----------

    public Task<BcResult<BcStudent>> FindStudentBySubmissionAsync(
        Guid submissionId, CancellationToken cancellationToken = default) =>
        ExecuteAsync<BcStudent>(
            () => _http.GetAsync($"students?$filter=portalSubmissionId eq {submissionId}", cancellationToken),
            async response =>
            {
                var list = await response.Content.ReadFromJsonAsync<BcList<BcStudent>>(Json, cancellationToken);
                var student = list?.Value.FirstOrDefault();
                return student is null
                    ? BcResult<BcStudent>.NotFound((int)response.StatusCode)
                    : BcResult<BcStudent>.Ok(student, (int)response.StatusCode);
            },
            cancellationToken);

    public Task<BcResult<BcStudent>> CreateStudentAsync(
        RegistrationSubmission submission, CancellationToken cancellationToken = default) =>
        ExecuteAsync<BcStudent>(
            () => _http.PostAsJsonAsync("students", BcStudentMapper.ToRequest(submission), Json, cancellationToken),
            async response =>
            {
                var created = await response.Content.ReadFromJsonAsync<BcStudent>(Json, cancellationToken);
                // BC may have saved the student even if we cannot read the answer.
                // Reporting a temporary failure is safe: the retry looks the student up first.
                return created is null || created.Id == Guid.Empty
                    ? BcResult<BcStudent>.Temporary((int)response.StatusCode,
                        "Business Central returned a response the portal could not read.")
                    : BcResult<BcStudent>.Ok(created, (int)response.StatusCode);
            },
            cancellationToken);

    public Task<BcResult<List<BcProgramme>>> GetOpenProgrammesAsync(CancellationToken cancellationToken = default) =>
    ExecuteAsync<List<BcProgramme>>(
        () => _http.GetAsync("programmes?$filter=openForRegistration eq true", cancellationToken),
        async response =>
        {
            var list = await response.Content.ReadFromJsonAsync<BcList<BcProgramme>>(Json, cancellationToken);
            return list is null
                ? BcResult<List<BcProgramme>>.Temporary((int)response.StatusCode,
                    "Business Central returned a response the portal could not read.")
                : BcResult<List<BcProgramme>>.Ok(list.Value, (int)response.StatusCode);
        },
        cancellationToken);

    public Task<BcResult<List<BcCountry>>> GetCountriesAsync(CancellationToken cancellationToken = default) =>
        ExecuteAsync<List<BcCountry>>(
            () => _http.GetAsync("countries", cancellationToken),
            async response =>
            {
                var list = await response.Content.ReadFromJsonAsync<BcList<BcCountry>>(Json, cancellationToken);
                return list is null
                    ? BcResult<List<BcCountry>>.Temporary((int)response.StatusCode,
                        "Business Central returned a response the portal could not read.")
                    : BcResult<List<BcCountry>>.Ok(list.Value, (int)response.StatusCode);
            },
            cancellationToken);

    // ---------- Shared plumbing ----------

    private async Task<BcResult<T>> ExecuteAsync<T>(
        Func<Task<HttpResponseMessage>> send,
        Func<HttpResponseMessage, Task<BcResult<T>>> onSuccess,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await send();
            return response.IsSuccessStatusCode
                ? await onSuccess(response)
                : await FailureAsync<T>(response, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Could not reach Business Central");
            return BcResult<T>.Temporary(null, "Could not reach Business Central.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return BcResult<T>.Temporary(null, "Business Central did not answer in time.");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Business Central returned JSON the portal could not read");
            return BcResult<T>.Temporary(null, "Business Central returned a response the portal could not read.");
        }
    }

    private async Task<BcResult<T>> FailureAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        var message = $"HTTP {status}: {await ReadErrorAsync(response, cancellationToken)}";

        _logger.LogWarning("Business Central call failed with HTTP {StatusCode}", status);

                // A missing permission is a problem with the portal's own setup, not with the
        // student's data, so it is worth retrying after an administrator fixes it.
        var isPermissionProblem =
            message.Contains("permission", StringComparison.OrdinalIgnoreCase);

        return status is 400 or 409 or 422 && !isPermissionProblem
            ? BcResult<T>.Permanent(status, message)
            : BcResult<T>.Temporary(status, message);
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = await response.Content.ReadFromJsonAsync<BcErrorEnvelope>(Json, cancellationToken);
            if (envelope?.Error is { } error)
            {
                var text = $"{error.Code}: {error.Message}";
                return text.Length <= 300 ? text : text[..300];
            }
        }
        catch (JsonException) { }
        catch (NotSupportedException) { }

        return response.ReasonPhrase ?? "No details.";
    }

    private static string Describe(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => "Business Central rejected the portal's credentials.",
        HttpStatusCode.Forbidden => "The portal's Business Central account lacks permission for this call.",
        HttpStatusCode.NotFound => "Endpoint not found. Check BaseUrl and CompanyId, and that the extension is published.",
        _ => $"Business Central answered with HTTP {(int)status}."
    };
}