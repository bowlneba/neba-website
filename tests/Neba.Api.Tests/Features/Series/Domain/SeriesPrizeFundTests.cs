using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Series;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.Series.Domain;

[UnitTest]
[Component("Series")]
public sealed class SeriesPrizeFundTests
{
    private static SeriesPrizeDefinition Row(int position, decimal amount)
        => SeriesPrizeDefinitionFactory.Create(position, amount);

    private static SeriesAggregate SeriesWithFund(params SeriesPrizeDefinition[] rows)
    {
        var series = SeriesFactory.Create();
        series.SetPrizeFund(rows, series.Version).IsError.ShouldBeFalse();

        return series;
    }

    [Fact(DisplayName = "SetPrizeFund should add the rows, bump Version and report a payout-only change")]
    public void SetPrizeFund_ShouldAddRows()
    {
        // Arrange
        var series = SeriesFactory.Create();
        var version = series.Version;

        // Act
        var result = series.SetPrizeFund([Row(1, 500m), Row(2, 0m)], version);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Changed.ShouldBeTrue();
        result.Value.ComputedNothing.ShouldBeTrue();
        result.Value.PrizeFundChanged.ShouldBeTrue();
        result.Value.PayoutsOrStandingsChanged.ShouldBeFalse();
        series.Version.ShouldBe(version + 1);
        series.PrizeFund.Select(prize => (prize.Position, prize.Amount)).ShouldBe([(1, 500m), (2, 0m)], ignoreOrder: true);
    }

    [Fact(DisplayName = "SetPrizeFund should replace the whole fund: change in place, add new rows and drop the rows left out")]
    public void SetPrizeFund_ShouldSyncRows()
    {
        // Arrange
        var series = SeriesWithFund(Row(1, 500m), Row(2, 300m));
        var kept = series.PrizeFund.Single(prize => prize.Position == 1);

        // Act
        var result = series.SetPrizeFund([Row(1, 600m), Row(3, 100m)], series.Version);

        // Assert
        result.IsError.ShouldBeFalse();
        series.PrizeFund.Select(prize => (prize.Position, prize.Amount)).ShouldBe([(1, 600m), (3, 100m)], ignoreOrder: true);
        series.PrizeFund.Single(prize => prize.Position == 1).ShouldBeSameAs(kept);
    }

    [Fact(DisplayName = "SetPrizeFund should change nothing and keep Version when the fund is already the submitted one")]
    public void SetPrizeFund_ShouldChangeNothing_WhenSame()
    {
        // Arrange
        var series = SeriesWithFund(Row(1, 500m));
        var version = series.Version;

        // Act
        var result = series.SetPrizeFund([Row(1, 500m)], version);

        // Assert
        result.Value.Changed.ShouldBeFalse();
        series.Version.ShouldBe(version);
    }

    [Fact(DisplayName = "SetPrizeFund should clear the fund when no row is submitted")]
    public void SetPrizeFund_ShouldClear_WhenEmpty()
    {
        // Arrange
        var series = SeriesWithFund(Row(1, 500m));

        // Act
        var result = series.SetPrizeFund([], series.Version);

        // Assert
        result.Value.Changed.ShouldBeTrue();
        series.PrizeFund.ShouldBeEmpty();
    }

    [Fact(DisplayName = "SetPrizeFund should refuse a stale Version")]
    public void SetPrizeFund_ShouldRefuseStaleVersion()
    {
        // Arrange
        var series = SeriesWithFund(Row(1, 500m));

        // Act
        var result = series.SetPrizeFund([Row(1, 600m)], series.Version + 1);

        // Assert
        result.FirstError.ShouldBe(SeriesAdvancementErrors.VersionConflict);
        series.PrizeFund.Single().Amount.ShouldBe(500m);
    }

    [Fact(DisplayName = "SetPrizeFund should report every broken rule and change nothing")]
    public void SetPrizeFund_ShouldReportEveryBrokenRule()
    {
        // Arrange
        var series = SeriesWithFund(Row(1, 500m));
        var version = series.Version;

        // Act
        var result = series.SetPrizeFund([Row(0, 1m), Row(2, -1m), Row(3, 1m), Row(3, 2m)], version);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Errors.ShouldBe([SeriesPayoutErrors.PositionInvalid, SeriesPayoutErrors.AmountInvalid, SeriesPayoutErrors.DuplicatePosition]);
        result.Errors.ShouldAllBe(error => error.Type == ErrorType.Validation);
        series.Version.ShouldBe(version);
        series.PrizeFund.Single().Amount.ShouldBe(500m);
    }
}