using System.Globalization;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Series;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class TaxEarningsDisplayTests
{
    [Theory(DisplayName = "The threshold line should go before the first row under it, only on All with a threshold")]
    [InlineData(new[] { 3000, 2500, 1500, 900 }, YearlyEarningsFilterValues.All, 2000, 2, TestDisplayName = "Between two rows")]
    [InlineData(new[] { 2000, 1999 }, YearlyEarningsFilterValues.All, 2000, 1, TestDisplayName = "Equal to the threshold counts as over")]
    [InlineData(new[] { 1500, 900 }, YearlyEarningsFilterValues.All, 2000, null, TestDisplayName = "Page starts under: the line was on an earlier page")]
    [InlineData(new[] { 3000, 2500 }, YearlyEarningsFilterValues.All, 2000, null, TestDisplayName = "Every row over: the line is on a later page")]
    [InlineData(new[] { 3000 }, YearlyEarningsFilterValues.All, 2000, null, TestDisplayName = "One row")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.AtOrOver, 2000, null, TestDisplayName = "At or over filter")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.AtOrOverNoSsn, 2000, null, TestDisplayName = "No SSN filter")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.LeftOut, 2000, null, TestDisplayName = "Left out filter")]
    [InlineData(new[] { 3000, 900 }, YearlyEarningsFilterValues.All, null, null, TestDisplayName = "No threshold")]
    public void ThresholdLineBefore_ShouldFindBoundary_WhenRulesAllow(int[] totals, string filter, int? threshold, int? expected)
    {
        // Arrange
        var rows = totals.Select(total => YearlyEarningsListItemResponseFactory.Create(total: total)).ToList();

        // Act
        var line = TaxEarningsDisplay.ThresholdLineBefore(rows, filter, threshold);

        // Assert
        line.ShouldBe(expected);
    }

    [Fact(DisplayName = "The line should compare Total, so a left-out bowler with a high total stays above it")]
    public void ThresholdLineBefore_ShouldCompareTotal_NotTheFlag()
    {
        // Arrange
        var rows = new[]
        {
            YearlyEarningsListItemResponseFactory.Create(total: 3_000m, isAtOrOverThreshold: false, leftOutReasons: [LeftOutReasonValues.Deceased]),
            YearlyEarningsListItemResponseFactory.Create(total: 1_000m, isAtOrOverThreshold: false),
        };

        // Act
        var line = TaxEarningsDisplay.ThresholdLineBefore(rows, YearlyEarningsFilterValues.All, 2_000m);

        // Assert
        line.ShouldBe(1);
    }

    [Theory(DisplayName = "Each check kind should put its detail in words")]
    [InlineData(ReadinessCheckKindValues.TournamentNotFinished, "tournamentEnd", "Ends Jun 7, 2026", TestDisplayName = "Not finished: end date")]
    [InlineData(ReadinessCheckKindValues.ResultsNotRecorded, "tournamentEnd", "Ended Jun 7, 2026", TestDisplayName = "Not recorded: end date")]
    [InlineData(ReadinessCheckKindValues.TournamentNotFinished, "empty", null, TestDisplayName = "Not finished, no date")]
    [InlineData(ReadinessCheckKindValues.SeriesPayoutNotSettled, "placementStep", "Placement Round, Oct 4, 2026", TestDisplayName = "Not settled: Placement")]
    [InlineData(ReadinessCheckKindValues.SeriesPayoutNotSettled, "finaleStep", "Finale, Oct 4, 2026", TestDisplayName = "Not settled: Finale")]
    [InlineData(ReadinessCheckKindValues.SeriesPayoutNotSettled, "unknownStep", "Semifinal, Oct 4, 2026", TestDisplayName = "Unknown step stays as sent")]
    [InlineData(ReadinessCheckKindValues.SeriesPlacementStale, "placementStep", "Placement Round, Oct 4, 2026", TestDisplayName = "Stale Placement")]
    [InlineData(ReadinessCheckKindValues.SeriesWithoutPlacement, "noStep", "Oct 4, 2026", TestDisplayName = "No Placement: date only")]
    [InlineData(ReadinessCheckKindValues.SkippedResultRows, "skippedUnmapped", "Software bowler 204512: No website bowler, 1 row, $150.00", TestDisplayName = "Skipped: Software id when no name")]
    [InlineData(ReadinessCheckKindValues.SkippedResultRows, "skippedDuplicate", "Doe, John: Duplicate rows, 2 rows, $150.00", TestDisplayName = "Skipped: name, plural rows")]
    [InlineData(ReadinessCheckKindValues.SkippedResultRows, "empty", "Unknown bowler", TestDisplayName = "Skipped: nothing known")]
    [InlineData(ReadinessCheckKindValues.NoThreshold, "empty", null, TestDisplayName = "No threshold: nothing to show")]
    [InlineData(ReadinessCheckKindValues.TinNotVerified, "bowler", "Doe, John", TestDisplayName = "TIN not verified: bowler name")]
    public void DetailText_ShouldDescribeDetail_PerKind(string kind, string shape, string? expected)
    {
        // Arrange
        var detail = Detail(shape);

        // Act
        var text = TaxEarningsDisplay.DetailText(kind, detail);

        // Assert
        text.ShouldBe(expected);
    }

    private static ReadinessDetailResponse Detail(string shape) => shape switch
    {
        "tournamentEnd" => ReadinessDetailResponseFactory.CreateTournamentEndDate(new DateOnly(2026, 6, 7)),
        "placementStep" => ReadinessDetailResponseFactory.CreateSeriesStep(step: PayoutSteps.Placement, date: new DateOnly(2026, 10, 4)),
        "finaleStep" => ReadinessDetailResponseFactory.CreateSeriesStep(step: PayoutSteps.Finale, date: new DateOnly(2026, 10, 4)),
        "unknownStep" => ReadinessDetailResponseFactory.CreateSeriesStep(step: "Semifinal", date: new DateOnly(2026, 10, 4)),
        "noStep" => ReadinessDetailResponseFactory.CreateSeriesStep(date: new DateOnly(2026, 10, 4), noStep: true),
        "skippedUnmapped" => ReadinessDetailResponseFactory.CreateSkippedRow(legacyBowlerId: 204_512),
        "skippedDuplicate" => ReadinessDetailResponseFactory.CreateSkippedRow(reason: SkippedResultReason.DuplicateRows),
        "bowler" => ReadinessDetailResponseFactory.Create(bowlerName: "Doe, John"),
        _ => ReadinessDetailResponseFactory.Create(),
    };

    [Theory(DisplayName = "Skipped reasons should read in words, and an unknown one should stay as sent")]
    [InlineData("UnmappedBowler", "No website bowler", TestDisplayName = "Unmapped")]
    [InlineData("DuplicateRows", "Duplicate rows", TestDisplayName = "Duplicate")]
    [InlineData("CannotBePlaced", "No place to record", TestDisplayName = "Cannot be placed")]
    [InlineData("Rejected", "Refused by the tournament", TestDisplayName = "Rejected")]
    [InlineData("SomethingNew", "SomethingNew", TestDisplayName = "Unknown")]
    public void SkippedReasonLabel_ShouldNameReason_WhenGiven(string reason, string expected)
    {
        // Arrange
        // Act
        var label = TaxEarningsDisplay.SkippedReasonLabel(reason);

        // Assert
        label.ShouldBe(expected);
    }

    [Fact(DisplayName = "Every SkippedResultReason the API can send should have its own label")]
    public void SkippedReasonLabel_ShouldCoverEveryReason_WhenApiSendsIt()
    {
        // Arrange
        var names = SkippedResultReason.List.Select(reason => reason.Name).ToList();

        // Act
        var unlabeled = names.Where(name => TaxEarningsDisplay.SkippedReasonLabel(name) == name).ToList();

        // Assert
        unlabeled.ShouldBeEmpty();
    }

    [Theory(DisplayName = "Left-out reasons should read in words, and an unknown one should stay as sent")]
    [InlineData(LeftOutReasonValues.Deceased, "Left out: deceased", TestDisplayName = "Deceased")]
    [InlineData(LeftOutReasonValues.OutsideUnitedStates, "Left out: address outside the US", TestDisplayName = "Outside the US")]
    [InlineData("moved", "Left out: moved", TestDisplayName = "Unknown")]
    public void LeftOutLabel_ShouldNameReason_WhenGiven(string reason, string expected)
    {
        // Arrange
        // Act
        var label = TaxEarningsDisplay.LeftOutLabel(reason);

        // Assert
        label.ShouldBe(expected);
    }

    [Theory(DisplayName = "Payout steps should read in words, and an unknown one should stay as sent")]
    [InlineData(PayoutSteps.Placement, "Placement Round", TestDisplayName = "Placement")]
    [InlineData(PayoutSteps.Finale, "Finale", TestDisplayName = "Finale")]
    [InlineData("Semifinal", "Semifinal", TestDisplayName = "Unknown")]
    public void StepLabel_ShouldNameStep_WhenGiven(string step, string expected)
    {
        // Arrange
        // Act
        var label = TaxEarningsDisplay.StepLabel(step);

        // Assert
        label.ShouldBe(expected);
    }

    [Fact(DisplayName = "An unknown filter should label as sent, with no count")]
    public void FilterLabel_ShouldFallBackToRaw_WhenFilterIsUnknown()
    {
        // Arrange
        var summary = TaxYearDetailResponseFactory.Create();

        // Act
        var label = TaxEarningsDisplay.FilterLabel("bogus", summary);

        // Assert
        label.ShouldBe("bogus");
    }

    [Theory(DisplayName = "Money should always show cents in US dollars")]
    [InlineData("2000", "$2,000.00", TestDisplayName = "Whole dollars")]
    [InlineData("600", "$600.00", TestDisplayName = "Hundreds")]
    [InlineData("0.5", "$0.50", TestDisplayName = "Under a dollar")]
    [InlineData("0", "$0.00", TestDisplayName = "Zero")]
    [InlineData("1234567.891", "$1,234,567.89", TestDisplayName = "Millions, rounded to cents")]
    public void Money_ShouldShowCents_WhenFormatted(string amount, string expected)
    {
        // Arrange
        var value = decimal.Parse(amount, CultureInfo.InvariantCulture);

        // Act
        var text = TaxEarningsDisplay.Money(value);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "A tax year should run from 2000 to 2100")]
    [InlineData(1999, false, TestDisplayName = "1999")]
    [InlineData(2000, true, TestDisplayName = "2000")]
    [InlineData(2100, true, TestDisplayName = "2100")]
    [InlineData(2101, false, TestDisplayName = "2101")]
    public void IsTaxYear_ShouldAcceptRange_WhenChecked(int year, bool expected)
    {
        // Arrange
        // Act
        var result = TaxEarningsDisplay.IsTaxYear(year);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact(DisplayName = "A check with a severity the website does not know should count as blocking")]
    public void BlockingCount_ShouldCountUnknownSeverity_AsBlocking()
    {
        // Arrange
        var readiness = TaxYearReadinessResponseFactory.Create(checks:
        [
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.ResultsNotRecorded),
            ReadinessCheckResponseFactory.Create(kind: ReadinessCheckKindValues.SeriesPlacementStale),
            ReadinessCheckResponseFactory.Create(severity: "urgent"),
        ]);

        // Act
        var count = TaxEarningsDisplay.BlockingCount(readiness);

        // Assert
        count.ShouldBe(2);
    }
}