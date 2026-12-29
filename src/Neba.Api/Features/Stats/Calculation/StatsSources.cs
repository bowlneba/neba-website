using Microsoft.FeatureManagement;

namespace Neba.Api.Features.Stats.Calculation;

/// <summary>The stats sources that are read from the website in place of the Software, one flag each.</summary>
[Flags]
internal enum StatsSources
{
    None = 0,
    Tournaments = 1,
    Bowlers = 2,
    Qualifying = 4,
    MatchPlay = 8,
    NoSideCuts = 16,
    PlacementPlay = 32,
}

internal static class StatsSourceFlags
{
    extension(IFeatureManager features)
    {
        public async Task<StatsSources> ReadStatsSourcesAsync()
        {
            var sources = StatsSources.None;
            foreach (var source in Enum.GetValues<StatsSources>().Where(s => s != StatsSources.None))
            {
                if (await features.IsEnabledAsync($"StatsFromWebsite_{source}"))
                {
                    sources |= source;
                }
            }

            return sources;
        }
    }
}
