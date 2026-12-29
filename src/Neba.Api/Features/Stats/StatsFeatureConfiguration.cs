using Neba.Api.Features.Stats.Calculation;

namespace Neba.Api.Features.Stats;

internal static class StatsFeatureConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddStats()
        {
            services.AddScoped<SeasonStatsBuilder>();
            services.AddScoped<SeasonStatsRegenerator>();

            return services;
        }
    }
}
