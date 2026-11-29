using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPlacementPlayTests
{
    private static AdvancementFacts WithPlay(AdvancementHarness harness, PlacementPlay play)
        => harness.Facts with { Placement = play };

    [Fact(DisplayName = "Advance should order the Placement Round by the match play in the facts")]
    public void Advance_ShouldUseMatchPlay()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement);
        var champion = harness.Field[^1];
        var play = PlacementPlayFactory.Create(matchPlay: new Dictionary<Neba.Api.Features.Bowlers.Domain.BowlerId, MatchPlayFinish>
        {
            [champion] = MatchPlayFinishFactory.Create(MatchPlayFinish.ChampionRound),
        });

        // Act
        var result = harness.Series.Advance(harness.Stage(1).TournamentId, WithPlay(harness, play), AdvancementHarness.Now);

        // Assert
        result.PlacementPlayProblem.ShouldBeNull();
        harness.Series.Positions.Single(p => p.Position == 1).BowlerId.ShouldBe(champion);
    }

    [Fact(DisplayName = "Advance should leave the Placement Stage Pending with no positions when match play cannot be read")]
    public void Advance_ShouldNotComputePlacement_WhenPlayUnavailable()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement);
        var facts = WithPlay(harness, PlacementPlay.Unavailable("Down."));

        // Act
        var result = harness.Series.Advance(harness.Stage(1).TournamentId, facts, AdvancementHarness.Now);

        // Assert
        result.PlacementPlayProblem.ShouldBe("Down.");
        harness.Stage(2).Status.ShouldBe(StageStatus.Pending);
        harness.Series.Positions.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Recompute should report the problem and keep saved positions when match play cannot be read")]
    [InlineData(false, TestDisplayName = "Computed Placement")]
    [InlineData(true, TestDisplayName = "Official Placement")]
    public void Recompute_ShouldKeepPositions_WhenPlayUnavailable(bool official)
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement).Advanced();
        if (official)
        {
            _ = harness.MakeReadyOfficial();
        }

        var before = harness.Series.Positions.Select(p => (p.BowlerId, p.Position)).ToList();
        var facts = WithPlay(harness, PlacementPlay.Unavailable("Down."));

        // Act
        var result = harness.Series.Recompute(harness.Stage(2).Id, OfficialReset.Confirmed, harness.Series.Version, facts, AdvancementHarness.Now);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PlacementPlayProblem.ShouldBe("Down.");
        harness.Series.Positions.Select(p => (p.BowlerId, p.Position)).ShouldBe(before);
        harness.Stage(2).Status.ShouldBe(official ? StageStatus.Official : StageStatus.Computed);
    }
}