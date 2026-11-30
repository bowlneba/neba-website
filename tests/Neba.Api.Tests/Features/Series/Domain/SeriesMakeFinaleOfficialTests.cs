using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesMakeFinaleOfficialTests
{
    private static readonly DateTimeOffset Later = AdvancementHarness.Now + AdvancementHarness.Grace;

    private static List<BowlerId> Finalists(AdvancementHarness harness)
        => [.. harness.Series.Positions.Where(p => p.IsFinalist == true).OrderByDescending(p => p.Position).Select(p => p.BowlerId)];

    private static AdvancementHarness Ordered(int finalistCount = FinaleHarness.FinalistCount)
    {
        var harness = FinaleHarness.PlacementPaid(finalistCount);
        harness.Series.SetFinaleOrder(Finalists(harness), OfficialReset.Refuse, harness.Series.Version).IsError.ShouldBeFalse();

        return harness;
    }

    private static ErrorOr<AdvanceResult> Mark(AdvancementHarness harness, int? version = null, params (int Position, decimal Amount)[] amounts)
        => harness.Series.MakeFinaleOfficial(
            version ?? harness.Series.Version,
            Later,
            [.. amounts.Select(a => SeriesPayoutAmountDefinitionFactory.Create(a.Position, a.Amount))]);

    [Fact(DisplayName = "MakeFinaleOfficial should pay each finalist for the finishing position and record the Official time")]
    public void MakeFinaleOfficial_ShouldPayByFinishingOrder()
    {
        // Arrange
        var harness = Ordered();
        var order = Finalists(harness);
        var version = harness.Series.Version;

        // Act
        var result = Mark(harness);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PayoutsSavedCount.ShouldBe(4);
        result.Value.PayoutsOrStandingsChanged.ShouldBeTrue();
        harness.Series.Version.ShouldBe(version + 1);
        harness.Series.FinaleOfficialAt.ShouldBe(Later);
        harness.Series.Payouts.Where(p => p.Position <= 4).OrderBy(p => p.Position).Select(p => (p.BowlerId, p.Amount))
            .ShouldBe(order.Select((bowler, index) => (bowler, 100m * (index + 1))));
        harness.Series.Payouts.Count.ShouldBe(8);
    }

    [Fact(DisplayName = "MakeFinaleOfficial should pay overrides, including zero")]
    public void MakeFinaleOfficial_ShouldPayOverrides()
    {
        // Arrange
        var harness = Ordered();

        // Act
        var result = Mark(harness, null, (3, 0m), (4, 250m));

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Series.Payouts.Single(p => p.Position == 3).Amount.ShouldBe(0m);
        harness.Series.Payouts.Single(p => p.Position == 4).Amount.ShouldBe(250m);
    }

    [Fact(DisplayName = "MakeFinaleOfficial should pay only the bowlers there are when the field is smaller than the finalist count")]
    public void MakeFinaleOfficial_ShouldPaySmallField()
    {
        // Arrange
        var harness = Ordered(finalistCount: 12);

        // Act
        var result = Mark(harness);

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Series.Payouts.Count.ShouldBe(AdvancementHarness.SlotCount);
    }

    [Fact(DisplayName = "MakeFinaleOfficial should refuse a missing prize amount and save nothing")]
    public void MakeFinaleOfficial_ShouldRefuseMissingAmount()
    {
        // Arrange
        var harness = Ordered();
        harness.Series.SetPrizeFund([SeriesPrizeDefinitionFactory.Create(1)], harness.Series.Version).IsError.ShouldBeFalse();

        // Act
        var result = Mark(harness);

        // Assert
        result.FirstError.Code.ShouldBe("Series.PrizeFund.Missing");
        ((int[])result.FirstError.Metadata![SeriesPayoutErrors.PayoutPositionsKey]).ShouldBe([2, 3, 4]);
        harness.Series.FinaleOfficialAt.ShouldBeNull();
        harness.Series.Payouts.Count.ShouldBe(4);
    }

    [Fact(DisplayName = "MakeFinaleOfficial should refuse a stale Version, a Placement Round that is not Official, a stale one and a missing order")]
    public void MakeFinaleOfficial_ShouldRefuseBlockedStates()
    {
        // Arrange
        var staleVersion = Ordered();
        var unofficial = FinaleHarness.Computed();
        var noOrder = FinaleHarness.PlacementPaid();
        var stalePlacement = Ordered();
        stalePlacement.SetResults(2, stalePlacement.Tournament(2).Results
            .Select(row => row with { Place = AdvancementHarness.SlotCount + 1 - row.Place }));
        _ = stalePlacement.Advance(1);

        // Act
        var first = Mark(staleVersion, version: 0);
        var second = Mark(unofficial);
        var third = Mark(noOrder);
        var fourth = Mark(stalePlacement);

        // Assert
        first.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
        second.FirstError.ShouldBe(SeriesPayoutErrors.PlacementNotOfficial);
        third.FirstError.ShouldBe(SeriesPayoutErrors.OrderNotEntered);
        fourth.FirstError.ShouldBe(SeriesPayoutErrors.PlacementStale);
    }

    [Fact(DisplayName = "MakeFinaleOfficial should refuse a Series with no Finale")]
    public void MakeFinaleOfficial_ShouldRefuseNoFinale()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement).Advanced();

        // Act
        var result = Mark(harness);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.NoFinale);
    }

    [Fact(DisplayName = "Repeating the mark should do nothing for the same amounts and be refused for different ones")]
    public void MakeFinaleOfficial_ShouldHandleRepeat()
    {
        // Arrange
        var harness = Ordered();
        Mark(harness).IsError.ShouldBeFalse();

        // Act
        var same = Mark(harness, 0, (1, 100m));
        var different = Mark(harness, 0, (1, 5m));

        // Assert
        same.Value.Changed.ShouldBeFalse();
        different.FirstError.Code.ShouldBe("Series.Payouts.AlreadySaved");
    }

    [Fact(DisplayName = "An Official Finale should refuse a replacement")]
    public void ReplaceFinalist_ShouldRefuseOfficialFinale()
    {
        // Arrange
        var harness = Ordered();
        Mark(harness).IsError.ShouldBeFalse();
        var finalist = Finalists(harness)[0];
        var below = harness.Series.Positions.First(p => p.IsFinalist == false).BowlerId;

        // Act
        var result = harness.Series.ReplaceFinalist(finalist, below, harness.Series.Version);

        // Assert
        result.FirstError.ShouldBe(SeriesPayoutErrors.FinaleAlreadyOfficial);
    }

    [Fact(DisplayName = "Changing the order of an Official Finale should need confirmation, then clear the finalist payouts and the Official mark")]
    public void SetFinaleOrder_ShouldReopenOfficialFinale()
    {
        // Arrange
        var harness = Ordered();
        Mark(harness).IsError.ShouldBeFalse();
        List<BowlerId> changed = [.. Finalists(harness)];
        changed.Reverse();

        // Act
        var refused = harness.Series.SetFinaleOrder(changed, OfficialReset.Refuse, harness.Series.Version);
        var confirmed = harness.Series.SetFinaleOrder(changed, OfficialReset.Confirmed, harness.Series.Version);

        // Assert
        refused.FirstError.ShouldBe(SeriesPayoutErrors.OrderConfirmationRequired);
        confirmed.IsError.ShouldBeFalse();
        confirmed.Value.PayoutsClearedCount.ShouldBe(4);
        confirmed.Value.PayoutsOrStandingsChanged.ShouldBeTrue();
        harness.Series.FinaleOfficialAt.ShouldBeNull();
        harness.Series.Payouts.Select(p => p.Position).ShouldBe([5, 6, 7, 8], ignoreOrder: true);
    }

    [Fact(DisplayName = "A confirmed Recompute should name and clear the payouts, the order and the Finale's Official mark")]
    public void Recompute_ShouldClearFinale()
    {
        // Arrange
        var harness = Ordered();
        Mark(harness).IsError.ShouldBeFalse();

        // Act
        var refused = harness.Recompute(2);
        var confirmed = harness.Recompute(2, confirm: true);

        // Assert
        refused.FirstError.Description.ShouldContain("8 saved payouts, the Finale finishing order and the Finale's Official mark");
        confirmed.Value.PayoutsClearedCount.ShouldBe(8);
        harness.Series.FinaleOfficialAt.ShouldBeNull();
        harness.Series.Positions.ShouldAllBe(p => p.FinalePosition == null);
    }
}