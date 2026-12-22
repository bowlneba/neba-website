using Neba.Api.Caching;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments;

[UnitTest]
[Component("Tournaments")]
public sealed class TournamentCacheTagTests
{
    // The Series write handlers clear this tag so a renamed Series or a new logo shows on the tournament pages
    // at once. If a tournament read ever stops carrying it, that eviction silently stops working.
    [Fact(DisplayName = "The cached tournament list and detail should both carry the tag the Series writes clear")]
    public void TournamentReads_ShouldCarryTheSeriesEvictionTag()
    {
        // Arrange & Act
        var list = CacheDescriptors.Tournaments.ListForSeason(SeasonId.New(), callerIsAuthenticated: false, callerHasTournamentManagementPermission: false, callerMaySetLanePattern: false);
        var detail = CacheDescriptors.Tournaments.TournamentDetail(TournamentId.New(), callerIsAuthenticated: true, callerHasTournamentManagementPermission: true, callerMaySetLanePattern: true);

        // Assert
        CacheDescriptors.Tournaments.Tag.ShouldBe("neba:tournaments");
        list.Tags.ShouldContain(CacheDescriptors.Tournaments.Tag);
        detail.Tags.ShouldContain(CacheDescriptors.Tournaments.Tag);
    }

    // A bowling center address save clears this tag so the new city and state show on the tournament pages.
    [Fact(DisplayName = "The cached tournament list and detail should both carry the bowling centers tag")]
    public void TournamentReads_ShouldCarryTheBowlingCentersTag()
    {
        // Arrange & Act
        var list = CacheDescriptors.Tournaments.ListForSeason(SeasonId.New(), callerIsAuthenticated: false, callerHasTournamentManagementPermission: false, callerMaySetLanePattern: false);
        var detail = CacheDescriptors.Tournaments.TournamentDetail(TournamentId.New(), callerIsAuthenticated: true, callerHasTournamentManagementPermission: true, callerMaySetLanePattern: true);

        // Assert
        list.Tags.ShouldContain("neba:bowling-centers");
        detail.Tags.ShouldContain("neba:bowling-centers");
    }

    [Fact(DisplayName = "The eligible-bowlers descriptor should carry the tags the results sync, delete, edit and bowler evictions clear")]
    public void EligibleBowlers_ShouldCarryEvictionTags_WhenBuilt()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var descriptor = CacheDescriptors.Tournaments.EligibleBowlers(id);

        // Assert
        CacheDescriptors.Tournaments.EligibleBowlersTag.ShouldBe("neba:tournaments:eligible-bowlers");
        descriptor.Key.ShouldBe($"neba:tournaments:{id}:eligible-bowlers");
        descriptor.Tags.ShouldBe(
            ["neba", CacheDescriptors.Tournaments.Tag, $"neba:tournaments:{id}", CacheDescriptors.Tournaments.EligibleBowlersTag, "neba:bowlers"],
            ignoreOrder: true);
    }
}