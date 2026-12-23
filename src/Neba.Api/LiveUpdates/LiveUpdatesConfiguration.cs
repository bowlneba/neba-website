namespace Neba.Api.LiveUpdates;

internal static class LiveUpdatesConfiguration
{
    extension(IServiceCollection services)
    {
        public void AddLiveUpdates()
        {
            services.AddSingleton<LiveUpdateHub>();
            services.AddHostedService<LiveUpdateListener>();
        }
    }
}
