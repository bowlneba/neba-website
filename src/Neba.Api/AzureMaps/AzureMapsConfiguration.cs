using Azure.Core;
using Azure.Identity;

using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Neba.Api.Geography;

namespace Neba.Api.AzureMaps;

internal static class AzureMapsConfiguration
{
    internal const string CredentialKey = "azure-maps";

    private static readonly Uri BaseAddress = new("https://atlas.microsoft.com/");

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddAzureMaps()
        {
            builder.Services
                .AddOptions<AzureMapsGeocodingSettings>()
                .Bind(builder.Configuration.GetSection(AzureMapsGeocodingSettings.SectionName));

            // Keyed, so tests can swap it and no other client picks it up.
            builder.Services.AddKeyedSingleton<TokenCredential>(CredentialKey, (_, _) => new DefaultAzureCredential());

            builder.Services.AddTransient(sp => new AzureMapsAuthorizationHandler(
                sp.GetRequiredKeyedService<TokenCredential>(CredentialKey),
                sp.GetRequiredService<IOptions<AzureMapsGeocodingSettings>>()));

            var client = builder.Services.AddHttpClient<IAddressGeocoder, AzureMapsGeocoder>(
                http => http.BaseAddress = BaseAddress);

            // AddServiceDefaults gives every client the standard handler (30 seconds in all). Replace it. The API is
            // marked experimental (EXTEXP0001).
#pragma warning disable EXTEXP0001
            client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
            client.AddStandardResilienceHandler(ConfigureResilience);

            // Added after resilience, so getting a token counts against the time limit.
            client.AddHttpMessageHandler<AzureMapsAuthorizationHandler>();

            builder.Services.AddSingleton<IAddressMatchProtector, AddressMatchProtector>();

            return builder;
        }
    }

    private static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(4);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
        options.Retry.MaxRetryAttempts = 1;
        options.Retry.Delay = TimeSpan.FromMilliseconds(500);
    }
}
