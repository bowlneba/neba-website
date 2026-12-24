using Neba.Website.Server.Services;

namespace Neba.Website.Server.LiveUpdates;

internal static class LiveUpdatesConfiguration
{
    extension(IServiceCollection services)
    {
        public void AddLiveUpdates()
        {
            var client = services
                .AddHttpClient(TournamentChangeSource.ClientName, (sp, http) =>
                {
                    http.BaseAddress = sp.GetRequiredService<NebaApiConfiguration>().BaseUrl;

                    // The stream reader has its own time limits.
                    http.Timeout = Timeout.InfiniteTimeSpan;
                });

            // The standard handler's time limits and retries suit short calls. A stream retries by itself.
#pragma warning disable EXTEXP0001
            client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001

            services.AddSingleton<ITournamentChangeSource, TournamentChangeSource>();
            services.AddSingleton<ITournamentChangeStreams, TournamentChangeStreams>();
        }
    }
}
