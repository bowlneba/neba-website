using Hangfire;

using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting;

namespace Neba.Api.TaxBandits;

internal static class TaxBanditsConfiguration
{
    internal const string TokenClient = "taxbandits-token";
    internal const string ApiClient = "taxbandits-api";
    internal const string FilingClient = "taxbandits-filing";

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddTaxBandits()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IValidateOptions<TaxBanditsSettings>, TaxBanditsSettingsValidator>());

            builder.Services
                .AddOptions<TaxBanditsSettings>()
                .Bind(builder.Configuration.GetSection(TaxBanditsSettings.SectionName))
                .ValidateOnStart();

            AddClient(builder.Services, TokenClient, TimeSpan.FromSeconds(10));
            AddClient(builder.Services, ApiClient, TimeSpan.FromSeconds(30));
            // Longer: one request holds up to 250 returns. A timeout is an unknown result and is never resent.
            AddClient(builder.Services, FilingClient, TimeSpan.FromSeconds(100));

            // From DI so a test can point both at a stand-in server. Not bindable from configuration.
            builder.Services.AddSingleton(services => TaxBanditsHosts.For(
                services.GetRequiredService<IOptions<TaxBanditsSettings>>().Value.Environment)!);
            builder.Services.AddSingleton<TaxBanditsTokenProvider>();
            builder.Services.AddScoped<ITinMatcher, TaxBanditsTinMatcher>();
            builder.Services.AddSingleton<TaxBanditsTinTokenizer>();
            builder.Services.AddScoped<IInformationReturnFiler, TaxBanditsReturnFiler>();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Checks the TaxBandits keys a minute after each start. Also listed in the dashboard, where staff can run it.
        /// </summary>
        public void UseTaxBanditsConnectionCheckJob()
        {
            using var scope = app.Services.CreateScope();
            var scheduler = scope.ServiceProvider.GetRequiredService<IBackgroundJobScheduler>();
            var job = new TaxBanditsConnectionCheckJob();

            scheduler.AddOrUpdateRecurring(TaxBanditsConnectionCheckJob.RecurringJobId, job, Cron.Never());

            // Once across replicas that start together.
            scheduler.EnqueueOnce(job, TaxBanditsConnectionCheckJob.RecurringJobId, TimeSpan.FromMinutes(1));
        }
    }

    private static void AddClient(IServiceCollection services, string name, TimeSpan timeout)
    {
        var client = services.AddHttpClient(name, http => http.Timeout = timeout)
            // A redirect would carry the credential headers to another host.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            // No URL or header logging.
            .RemoveAllLoggers();

        // No resend: each send can use a try. AddServiceDefaults gives every client the standard handler; the API
        // to remove it is marked experimental.
#pragma warning disable EXTEXP0001
        client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
    }
}