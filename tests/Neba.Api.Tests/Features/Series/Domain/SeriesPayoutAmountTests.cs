using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPayoutAmountTests
{
    // A Series with no Finale whose Placement Stage is Official, so every position has a payout of 100.
    private static SeriesAggregate Paid()
    {
        var harness = AdvancementHarness.Create(StageKind.Qualifying, StageKind.Placement).Advanced();
        harness.Series.SetPrizeFund(
            [.. Enumerable.Range(1, AdvancementHarness.SlotCount).Select(position => SeriesPrizeDefinitionFactory.Create(position, 100m))],
            harness.Series.Version).IsError.ShouldBeFalse();
        harness.MakeReadyOfficial();

        return harness.Series;
    }

    private static ErrorOr<AdvanceResult> Correct(SeriesAggregate series, int version, params (int Position, decimal Amount)[] amounts)
        => series.SetPayoutAmounts(
            [.. amounts.Select(a => SeriesPayoutAmountDefinitionFactory.Create(a.Position, a.Amount))], version);

    [Fact(DisplayName = "SetPayoutAmounts should split a tie: change only the named payouts and leave the prize fund alone")]
    public void SetPayoutAmounts_ShouldChangeNamedPayouts()
    {
        // Arrange
        var series = Paid();
        var version = series.Version;

        // Act
        var result = Correct(series, version, (7, 75m), (8, 75m));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ComputedNothing.ShouldBeTrue();
        result.Value.PayoutsSavedCount.ShouldBe(2);
        result.Value.PayoutsOrStandingsChanged.ShouldBeTrue();
        series.Version.ShouldBe(version + 1);
        series.Payouts.Where(p => p.Position >= 7).ShouldAllBe(p => p.Amount == 75m);
        series.Payouts.Where(p => p.Position < 7).ShouldAllBe(p => p.Amount == 100m);
        series.PrizeFund.ShouldAllBe(prize => prize.Amount == 100m);
    }

    [Fact(DisplayName = "SetPayoutAmounts should do nothing for amounts already saved, even with a stale Version")]
    public void SetPayoutAmounts_ShouldDoNothing_WhenSame()
    {
        // Arrange
        var series = Paid();

        // Act
        var result = Correct(series, 0, (1, 100m));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "SetPayoutAmounts should refuse a position with no payout and change nothing")]
    public void SetPayoutAmounts_ShouldRefuseUnpaidPosition()
    {
        // Arrange
        var series = Paid();

        // Act
        var result = Correct(series, series.Version, (1, 5m), (150, 5m));

        // Assert
        result.FirstError.Code.ShouldBe("Series.Payouts.NotPaid");
        result.FirstError.Type.ShouldBe(ErrorType.Conflict);
        ((int[])result.FirstError.Metadata![SeriesPayoutErrors.PayoutPositionsKey]).ShouldBe([150]);
        series.Payouts.Single(p => p.Position == 1).Amount.ShouldBe(100m);
    }

    [Fact(DisplayName = "SetPayoutAmounts should refuse a stale Version")]
    public void SetPayoutAmounts_ShouldRefuseStaleVersion()
    {
        // Arrange
        var series = Paid();

        // Act
        var result = Correct(series, 0, (1, 5m));

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
    }

    [Fact(DisplayName = "SetPayoutAmounts should report every broken rule")]
    public void SetPayoutAmounts_ShouldReportEveryBrokenRule()
    {
        // Arrange
        var series = Paid();

        // Act
        var result = Correct(series, series.Version, (0, 1m), (1, -1m), (2, 1m), (2, 1m));

        // Assert
        result.Errors.ShouldBe([SeriesPayoutErrors.PositionInvalid, SeriesPayoutErrors.AmountInvalid, SeriesPayoutErrors.DuplicatePosition]);
    }
}