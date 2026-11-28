using Neba.Api.Caching;
using Neba.Api.Features.Seasons.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.Series;

/// <summary>
/// Strict IFusionCache mocks for the Series write handlers, which clear the tournament cache tag after a status change, and
/// the season stats and Series tags after a payout or public standings change.
/// </summary>
internal static class SeriesCache
{
    private const string SeasonStatsTagPrefix = "neba:stats:seasons:";

    /// <summary>Accepts the tournament, season stats and Series tag evictions and nothing else.</summary>
    public static Mock<IFusionCache> Evicting()
    {
        var cache = new Mock<IFusionCache>(MockBehavior.Strict);
        cache.Setup(c => c.RemoveByTagAsync(CacheDescriptors.Tournaments.Tag, null, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.CompletedTask);
        cache.Setup(c => c.RemoveByTagAsync(CacheDescriptors.Series.Tag, null, CancellationToken.None))
            .Returns(ValueTask.CompletedTask);
        cache.Setup(c => c.RemoveByTagAsync(
                It.Is<string>(tag => tag.StartsWith(SeasonStatsTagPrefix, StringComparison.Ordinal)), null, CancellationToken.None))
            .Returns(ValueTask.CompletedTask);

        return cache;
    }

    /// <summary>Has no setup, so any cache call fails the test.</summary>
    public static Mock<IFusionCache> Untouched()
        => new(MockBehavior.Strict);

    public static void VerifyEvictedOnce(Mock<IFusionCache> cache)
        => cache.Verify(c => c.RemoveByTagAsync(CacheDescriptors.Tournaments.Tag, null, It.IsAny<CancellationToken>()), Times.Once);

    /// <summary>The season's stats and the Series tag were each cleared once.</summary>
    public static void VerifyPayoutCachesEvictedOnce(Mock<IFusionCache> cache, SeasonId seasonId)
    {
        cache.Verify(c => c.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(seasonId), null, CancellationToken.None), Times.Once);
        cache.Verify(c => c.RemoveByTagAsync(CacheDescriptors.Series.Tag, null, CancellationToken.None), Times.Once);
    }
}
