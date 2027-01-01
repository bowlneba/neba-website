using Neba.Api.Caching;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments;

/// <summary>What a saved change to a fund makes stale. The save is done, so a cancelled request must not skip it.</summary>
internal static class SidePrizeFundCacheEviction
{
    public static async Task EvictAsync(IFusionCache cache, TournamentId tournamentId, SeasonId seasonId, bool cashChanged)
    {
        await cache.RemoveByTagAsync($"neba:tournaments:{tournamentId}", token: CancellationToken.None);
        await cache.RemoveByTagAsync($"neba:tournaments:{seasonId}", token: CancellationToken.None);
        await cache.RemoveByTagAsync(CacheDescriptors.Sponsors.SponsorshipsTag, token: CancellationToken.None);

        if (cashChanged)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(seasonId), token: CancellationToken.None);
        }
    }
}