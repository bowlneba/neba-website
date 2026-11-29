using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesFinalistReplacementTests
{
    private static BowlerId At(AdvancementHarness harness, int position)
        => harness.Series.Positions.Single(p => p.Position == position).BowlerId;

    private static ErrorOr.ErrorOr<AdvanceResult> Replace(AdvancementHarness harness, int outgoing, int incoming)
        => harness.Series.ReplaceFinalist(At(harness, outgoing), At(harness, incoming), harness.Series.Version);

    [Fact(DisplayName = "ReplaceFinalist should swap position and finalist status and move the payout with its position")]
    public void ReplaceFinalist_ShouldSwapAndMovePayout()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var finalist = At(harness, 2);
        var below = At(harness, 6);
        var version = harness.Series.Version;

        // Act
        var result = Replace(harness, 2, 6);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ComputedNothing.ShouldBeTrue();
        result.Value.PayoutsOrStandingsChanged.ShouldBeTrue();
        harness.Series.Version.ShouldBe(version + 1);
        At(harness, 2).ShouldBe(below);
        At(harness, 6).ShouldBe(finalist);
        harness.Series.Positions.Single(p => p.BowlerId == below).IsFinalist.ShouldBe(true);
        harness.Series.Positions.Single(p => p.BowlerId == finalist).IsFinalist.ShouldBe(false);
        harness.Series.Payouts.Single(p => p.Position == 6).BowlerId.ShouldBe(finalist);
        harness.Series.Payouts.ShouldNotContain(p => p.BowlerId == below);
    }

    [Fact(DisplayName = "Swapping the same two back should undo the replacement")]
    public void ReplaceFinalist_ShouldUndo()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var finalist = At(harness, 4);
        var below = At(harness, 5);
        Replace(harness, 4, 5).IsError.ShouldBeFalse();

        // Act
        var result = harness.Series.ReplaceFinalist(below, finalist, harness.Series.Version);

        // Assert
        result.IsError.ShouldBeFalse();
        At(harness, 4).ShouldBe(finalist);
        At(harness, 5).ShouldBe(below);
        harness.Series.Payouts.Single(p => p.Position == 5).BowlerId.ShouldBe(below);
    }

    [Fact(DisplayName = "A replacement should not make the Official Placement Stage stale when a job reruns")]
    public void ReplaceFinalist_ShouldNotMakePlacementStale()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        Replace(harness, 4, 5).IsError.ShouldBeFalse();

        // Act
        var result = harness.Advance(1);

        // Assert
        result.Changed.ShouldBeFalse();
        harness.Stage(2).IsStale.ShouldBeFalse();
    }

    [Fact(DisplayName = "A confirmed Recompute should name and clear the replacement")]
    public void Recompute_ShouldClearReplacement()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var finalist = At(harness, 4);
        Replace(harness, 4, 5).IsError.ShouldBeFalse();
        var refused = harness.Recompute(2);

        // Act
        var result = harness.Recompute(2, confirm: true);

        // Assert
        refused.FirstError.Description.ShouldContain("4 saved payouts and the finalist replacements");
        result.IsError.ShouldBeFalse();
        At(harness, 4).ShouldBe(finalist);
        harness.Series.Positions.Single(p => p.BowlerId == finalist).IsFinalist.ShouldBe(true);
    }

    [Theory(DisplayName = "ReplaceFinalist should refuse a pair that is not a finalist and then a non-finalist")]
    [InlineData(5, 6, "Series.Finale.Replacement.OutgoingNotFinalist", TestDisplayName = "outgoing is not a finalist")]
    [InlineData(1, 2, "Series.Finale.Replacement.IncomingAlreadyFinalist", TestDisplayName = "incoming is a finalist")]
    public void ReplaceFinalist_ShouldRefuseWrongPair(int outgoing, int incoming, string code)
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();

        // Act
        var result = Replace(harness, outgoing, incoming);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "ReplaceFinalist should refuse a bowler with no Series Position and a stale Version")]
    public void ReplaceFinalist_ShouldRefuseUnknownBowlerAndStaleVersion()
    {
        // Arrange
        var harness = FinaleHarness.PlacementPaid();
        var finalist = At(harness, 1);

        // Act
        var unknown = harness.Series.ReplaceFinalist(finalist, BowlerId.New(), harness.Series.Version);
        var stale = harness.Series.ReplaceFinalist(finalist, At(harness, 5), harness.Series.Version + 1);

        // Assert
        unknown.FirstError.ShouldBe(SeriesPayoutErrors.BowlerNotPositioned);
        stale.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
    }

    [Fact(DisplayName = "ReplaceFinalist should refuse a Series with no Finale, and one whose Placement Round is not Official")]
    public void ReplaceFinalist_ShouldRefuseWithoutFinaleOrOfficialPlacement()
    {
        // Arrange
        var noFinale = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement).Advanced();
        var computed = FinaleHarness.Computed();

        // Act
        var first = noFinale.Series.ReplaceFinalist(BowlerId.New(), BowlerId.New(), noFinale.Series.Version);
        var second = Replace(computed, 1, 5);

        // Assert
        first.FirstError.ShouldBe(SeriesPayoutErrors.NoFinale);
        second.FirstError.ShouldBe(SeriesPayoutErrors.PlacementNotOfficial);
    }
}