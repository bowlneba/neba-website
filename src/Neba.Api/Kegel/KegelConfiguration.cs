using System.Net;

using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Polly;

namespace Neba.Api.Kegel;

internal static class KegelConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddKegelPatternLibrary()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services
                .AddOptions<KegelSettings>()
                .Bind(builder.Configuration.GetSection(KegelSettings.SectionName))
                .Validate(settings => settings.BaseAddress is { IsAbsoluteUri: true }, "Kegel:BaseAddress is required.")
                .ValidateOnStart();

            var client = builder.Services
                .AddHttpClient<IKegelPatternLibrary, KegelPatternLibrary>((services, http) =>
                    http.BaseAddress = services.GetRequiredService<IOptions<KegelSettings>>().Value.BaseAddress)
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    AutomaticDecompression = DecompressionMethods.All
                });

            // Replace the standard handler AddServiceDefaults adds. The API is marked experimental.
#pragma warning disable EXTEXP0001
            client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
            client.AddStandardResilienceHandler(ConfigureResilience);

            return builder;
        }
    }

    private static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2.5);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(7);
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.Delay = TimeSpan.FromMilliseconds(500);
        options.Retry.BackoffType = DelayBackoffType.Constant;
        options.Retry.UseJitter = false;
        options.Retry.ShouldRetryAfterHeader = false;
        options.Retry.ShouldHandle = args => ValueTask.FromResult(
            HttpClientResiliencePredicates.IsTransient(args.Outcome)
            || (args.Outcome.Result is { } response && KegelPatternLibrary.IsMissing(response.StatusCode)));
    }
}
