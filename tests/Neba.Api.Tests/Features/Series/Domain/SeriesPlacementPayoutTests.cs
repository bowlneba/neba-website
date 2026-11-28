using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPlacementPayoutTests
{
    private const int Field = AdvancementHarness.SlotCount;
    private const int FinalistCount = 4;

    private static readonly DateTimeOffset Later = AdvancementHarness.Now + AdvancementHarness.Grace;

    // A Qualifying and a Placement Stage, both Computed, the Qualifying Stage Official and the Placement Stage ready.
    private static AdvancementHarness Ready(bool withFinale)
    {
        var harness = AdvancementHarness.CreateWithFinale(
            withFinale ? SeriesFinaleDefinitionFactory.Create(finalistCount: FinalistCount, date: new DateOnly(2025, 12, 1)) : null,
            StageKind.Qualifying,
            StageKind.Placement).Advanced();
        harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Later).IsError.ShouldBeFalse();
        harness.Series.MakePointsListOfficial(harness.Series.Version, Later).IsError.ShouldBeFalse();

        return harness;
    }

    private static void SetFund(AdvancementHarness harness, IEnumerable<int> positions, decimal amount = 100m)
        => harness.Series.SetPrizeFund(
            [.. positions.Select(position => SeriesPrizeDefinitionFactory.Create(position, amount * position))],
            harness.Series.Version).IsError.ShouldBeFalse();

    private static ErrorOr<AdvanceResult> MarkPlacement(AdvancementHarness harness)
        => harness.Series.MakeOfficial(harness.Stage(2).Id, harness.Series.Version, Later);

    private static AdvancementHarness Paid(bool withFinale)
    {
        var harness = Ready(withFinale);
        SetFund(harness, Enumerable.Range(1, Field));
        MarkPlacement(harness).IsError.ShouldBeFalse();

        return harness;
    }

    [Theory(DisplayName = "Marking the Placement Stage Official should pay every position below the finalist cut, or every position with no Finale")]
    [InlineData(true, 5, TestDisplayName = "with a Finale")]
    [InlineData(false, 1, TestDisplayName = "with no Finale")]
    public void MakeOfficial_ShouldPaySettledPositions(bool withFinale, int firstPaid)
    {
        // Arrange
        var harness = Ready(withFinale);
        SetFund(harness, Enumerable.Range(firstPaid, Field - firstPaid + 1));
        var version = harness.Series.Version;

        // Act
        var result = MarkPlacement(harness);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PayoutsSavedCount.ShouldBe(Field - firstPaid + 1);
        result.Value.PayoutsOrStandingsChanged.ShouldBeTrue();
        harness.Series.Version.ShouldBe(version + 1);
        var expected = harness.Series.Positions.Where(p => p.Position >= firstPaid)
            .Select(p => (p.Position, p.BowlerId, Amount: 100m * p.Position));
        harness.Series.Payouts.Select(p => (p.Position, p.BowlerId, p.Amount)).ShouldBe(expected, ignoreOrder: true);
    }

    [Fact(DisplayName = "Marking the Placement Stage Official should be refused, naming the positions with no amount, and save nothing")]
    public void MakeOfficial_ShouldRefuse_WhenAmountsAreMissing()
    {
        // Arrange
        var harness = Ready(withFinale: true);
        SetFund(harness, [5, 7]);
        var version = harness.Series.Version;

        // Act
        var result = MarkPlacement(harness);

        // Assert
        result.FirstError.Code.ShouldBe("Series.PrizeFund.Missing");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        ((int[])result.FirstError.Metadata![SeriesPayoutErrors.PayoutPositionsKey]).ShouldBe([6, 8]);
        harness.Stage(2).Status.ShouldBe(StageStatus.Computed);
        harness.Series.Payouts.ShouldBeEmpty();
        harness.Series.Version.ShouldBe(version);
    }

    [Fact(DisplayName = "A prize amount of zero should save a payout of zero")]
    public void MakeOfficial_ShouldSaveZeroPayout()
    {
        // Arrange
        var harness = Ready(withFinale: true);
        SetFund(harness, Enumerable.Range(5, 4), amount: 0m);

        // Act
        var result = MarkPlacement(harness);

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Series.Payouts.Count.ShouldBe(4);
        harness.Series.Payouts.ShouldAllBe(payout => payout.Amount == 0m);
    }

    [Fact(DisplayName = "Marking a Qualifying Stage Official should save no payout")]
    public void MakeOfficial_ShouldNotPay_ForQualifyingStage()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement).Advanced();

        // Act
        var result = harness.Series.MakeOfficial(harness.Stage(1).Id, harness.Series.Version, Later);

        // Assert
        result.Value.PayoutsOrStandingsChanged.ShouldBeFalse();
        harness.Series.Payouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Editing or removing a prize amount should leave saved payouts alone")]
    public void SetPrizeFund_ShouldNotChangePayouts()
    {
        // Arrange
        var harness = Paid(withFinale: false);
        var paid = harness.Series.Payouts.Select(p => (p.Position, p.BowlerId, p.Amount)).ToList();

        // Act
        SetFund(harness, [1], amount: 999m);

        // Assert
        harness.Series.Payouts.Select(p => (p.Position, p.BowlerId, p.Amount)).ShouldBe(paid, ignoreOrder: true);
    }

    [Fact(DisplayName = "A Recompute that reaches the paid Placement Stage should say what it will clear, and change nothing without confirmation")]
    public void Recompute_ShouldNameCommitments_WhenNotConfirmed()
    {
        // Arrange
        var harness = Paid(withFinale: true);

        // Act
        var result = harness.Recompute(1);

        // Assert
        result.FirstError.Code.ShouldBe("Series.Recompute.ConfirmationRequired");
        result.FirstError.Description.ShouldBe(
            "The point list and tournaments 1, 2 are official. Recomputing resets them to Computed. This also clears 4 saved payouts. Confirm to continue.");
        harness.Series.Payouts.Count.ShouldBe(4);
    }

    [Fact(DisplayName = "A confirmed Recompute of the paid Placement Stage should clear the payouts and keep the prize fund")]
    public void Recompute_ShouldClearPayouts_WhenConfirmed()
    {
        // Arrange
        var harness = Paid(withFinale: true);

        // Act
        var result = harness.Recompute(2, confirm: true);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PayoutsClearedCount.ShouldBe(4);
        result.Value.PayoutsOrStandingsChanged.ShouldBeTrue();
        harness.Stage(2).Status.ShouldBe(StageStatus.Computed);
        harness.Series.Payouts.ShouldBeEmpty();
        harness.Series.PrizeFund.Count.ShouldBe(Field);
    }

    [Fact(DisplayName = "A confirmed Recompute should clear the payouts even when the Placement Stage can no longer compute")]
    public void Recompute_ShouldClearPayouts_WhenPlacementCannotCompute()
    {
        // Arrange
        var harness = Paid(withFinale: true).SetStatus(2, TournamentStatus.Scheduled);

        // Act
        var result = harness.Recompute(2, confirm: true);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.PayoutsClearedCount.ShouldBe(4);
        harness.Stage(2).Status.ShouldBe(StageStatus.Computed);
        harness.Stage(2).IsStale.ShouldBeTrue();
        harness.Series.Payouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A job that finds the paid Placement Stage out of date should mark it stale and keep the payouts")]
    public void Advance_ShouldKeepPayouts_WhenOfficialPlacementChanges()
    {
        // Arrange
        var harness = Paid(withFinale: true).SwapFirstTwoPlaces(1);
        harness.SetResults(2, harness.Tournament(2).Results.Select(row => row with { Place = Field + 1 - row.Place }));

        // Act
        var result = harness.Advance(1);

        // Assert
        result.PayoutsClearedCount.ShouldBe(0);
        harness.Stage(2).Status.ShouldBe(StageStatus.Official);
        harness.Stage(2).IsStale.ShouldBeTrue();
        harness.Series.Payouts.Count.ShouldBe(4);
    }

    private static ErrorOr<AdvanceResult> MarkPlacementWith(AdvancementHarness harness, int? version, params (int Position, decimal Amount)[] amounts)
        => harness.Series.MakeOfficial(
            harness.Stage(2).Id,
            version ?? harness.Series.Version,
            Later,
            [.. amounts.Select(a => SeriesPayoutAmountDefinitionFactory.Create(a.Position, a.Amount))]);

    [Fact(DisplayName = "Override amounts should be paid in place of the prize fund, which does not change, and need not add up to it")]
    public void MakeOfficial_ShouldPayOverrides()
    {
        // Arrange
        var harness = Ready(withFinale: true);
        SetFund(harness, Enumerable.Range(5, 4));

        // Act
        var result = MarkPlacementWith(harness, null, (7, 175m), (8, 175m));

        // Assert
        result.IsError.ShouldBeFalse();
        harness.Series.Payouts.Select(p => (p.Position, p.Amount))
            .ShouldBe([(5, 500m), (6, 600m), (7, 175m), (8, 175m)], ignoreOrder: true);
        harness.Series.PrizeFund.Single(prize => prize.Position == 7).Amount.ShouldBe(700m);
    }

    [Fact(DisplayName = "Every settled position should still need a prize amount when it has an override")]
    public void MakeOfficial_ShouldStillNeedPrizeAmount_WithOverride()
    {
        // Arrange
        var harness = Ready(withFinale: true);
        SetFund(harness, [5, 6, 7]);

        // Act
        var result = MarkPlacementWith(harness, null, (8, 100m));

        // Assert
        result.FirstError.Code.ShouldBe("Series.PrizeFund.Missing");
        harness.Series.Payouts.ShouldBeEmpty();
    }

    [Theory(DisplayName = "An override that breaks a rule or names a position this mark does not pay should be refused")]
    [InlineData(1, 10, "Series.Payouts.NotSettledHere", TestDisplayName = "a finalist position")]
    [InlineData(5, -1, "Series.PrizeFund.AmountInvalid", TestDisplayName = "a negative amount")]
    [InlineData(0, 10, "Series.PrizeFund.PositionInvalid", TestDisplayName = "position zero")]
    public void MakeOfficial_ShouldRefuseBadOverride(int position, int amount, string code)
    {
        // Arrange
        var harness = Ready(withFinale: true);
        SetFund(harness, Enumerable.Range(1, Field));

        // Act
        var result = MarkPlacementWith(harness, null, (position, amount));

        // Assert
        result.FirstError.Code.ShouldBe(code);
        result.FirstError.Type.ShouldBe(ErrorType.Validation);
        harness.Stage(2).Status.ShouldBe(StageStatus.Computed);
        harness.Series.Payouts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Amounts on a Stage that pays nothing should be refused")]
    public void MakeOfficial_ShouldRefuseAmounts_ForQualifyingStage()
    {
        // Arrange
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement).Advanced();

        // Act
        var result = harness.Series.MakeOfficial(
            harness.Stage(1).Id, harness.Series.Version, Later, [SeriesPayoutAmountDefinitionFactory.Create()]);

        // Assert
        result.FirstError.Code.ShouldBe("Series.Payouts.NotSettledHere");
        harness.Stage(1).Status.ShouldBe(StageStatus.Computed);
    }

    [Fact(DisplayName = "Repeating a mark with the amounts that were paid should do nothing, even with a stale Version")]
    public void MakeOfficial_ShouldDoNothing_WhenRepeatedWithPaidAmounts()
    {
        // Arrange
        var harness = Ready(withFinale: true);
        SetFund(harness, Enumerable.Range(5, 4));
        MarkPlacementWith(harness, null, (7, 175m)).IsError.ShouldBeFalse();

        // Act
        var result = MarkPlacementWith(harness, version: 0, (7, 175m), (5, 500m));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "Repeating a mark with different amounts should be refused, naming the positions")]
    public void MakeOfficial_ShouldRefuse_WhenRepeatedWithDifferentAmounts()
    {
        // Arrange
        var harness = Paid(withFinale: true);

        // Act
        var result = MarkPlacementWith(harness, null, (7, 1m), (5, 500m));

        // Assert
        result.FirstError.Code.ShouldBe("Series.Payouts.AlreadySaved");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        ((int[])result.FirstError.Metadata![SeriesPayoutErrors.PayoutPositionsKey]).ShouldBe([7]);
        harness.Series.Payouts.Single(p => p.Position == 7).Amount.ShouldBe(700m);
    }
}
