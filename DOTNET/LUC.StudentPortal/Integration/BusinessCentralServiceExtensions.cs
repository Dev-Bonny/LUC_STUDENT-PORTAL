using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace LUC.StudentPortal.Integration;

public static class BusinessCentralServiceExtensions
{
    public static IServiceCollection AddBusinessCentralIntegration(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BusinessCentralOptions>()
            .Bind(configuration.GetSection(BusinessCentralOptions.SectionName))
            .Validate(BusinessCentralOptions.IsValid,
                "BusinessCentral:BaseUrl must be an absolute URL (https unless the server is on this machine), " +
                "BusinessCentral:CompanyId must be set, and TimeoutSeconds must be between 1 and 300.")
            .ValidateOnStart();

        services.AddHttpClient<IBusinessCentralClient, BusinessCentralClient>((sp, client) =>
            {
                var o = sp.GetRequiredService<IOptions<BusinessCentralOptions>>().Value;
                client.BaseAddress = new Uri(
                    $"{o.BaseUrl.TrimEnd('/')}/api/luc/registration/v1.0/companies({o.CompanyId})/");
                client.Timeout = TimeSpan.FromSeconds(o.TimeoutSeconds);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(sp =>
            {
                var o = sp.GetRequiredService<IOptions<BusinessCentralOptions>>().Value;
                var handler = new HttpClientHandler();

                if (!string.IsNullOrWhiteSpace(o.Username))
                    handler.Credentials = new NetworkCredential(o.Username, o.Password, o.Domain ?? string.Empty);
                else
                    handler.UseDefaultCredentials = true;

                return handler;
            });

        return services;
    }
}