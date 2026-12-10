using System.Globalization;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class SeriesPayoutSettlementTests
{
    private static DateOnly? Date(string? value)
        => value is null ? null : DateOnly.Parse(value, CultureInfo.InvariantCulture);

    [Theory(DisplayName = "Check should date each Series step and name the check it fails in that year")]
    // placementEnd (null = no Placement stage), cancelled, placementOfficial, stale, finaleDate, finaleOfficial, latestStageEnd, year, expectedKind, expectedStep
    [InlineData("2026-10-04", false, true, false, null, false, "2026-10-04", 2026, null, null, TestDisplayName = "Official Placement, no Finale: settled")]
    [InlineData("2026-10-04", false, false, false, null, false, "2026-10-04", 2026, "seriesPayoutNotSettled", "Placement", TestDisplayName = "Placement not Official: not settled")]
    [InlineData("2026-10-04", false, true, true, null, false, "2026-10-04", 2026, "seriesPlacementStale", "Placement", TestDisplayName = "Official but stale Placement: a warning")]
    [InlineData("2026-12-13", false, true, false, "2027-01-09", false, "2026-12-13", 2026, null, null, TestDisplayName = "December Placement settled; the January Finale is not 2026's")]
    [InlineData("2026-12-13", false, true, false, "2027-01-09", false, "2026-12-13", 2027, "seriesPayoutNotSettled", "Finale", TestDisplayName = "January Finale not Official fails in 2027")]
    [InlineData("2026-12-13", false, true, false, "2027-01-09", true, "2026-12-13", 2027, null, null, TestDisplayName = "January Finale Official settles 2027")]
    [InlineData(null, false, false, false, "2027-01-09", false, "2026-12-13", 2027, "seriesWithoutPlacement", null, TestDisplayName = "No Placement Round fails in the Finale's year")]
    [InlineData(null, false, false, false, "2027-01-09", false, "2026-12-13", 2026, null, null, TestDisplayName = "No Placement Round does not fail in the last stage's year when there is a Finale")]
    [InlineData("2026-11-08", true, false, false, null, false, "2026-11-08", 2026, "seriesWithoutPlacement", null, TestDisplayName = "Cancelled Placement, no Finale: fails in the latest stage's year")]
    public void Check_ShouldDateAndSettleEachStep(
        string? placementEnd, bool cancelled, bool placementOfficial, bool stale,
        string? finaleDate, bool finaleOfficial, string? latestStageEnd, int year, string? expectedKind, string? expectedStep)
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(
            hasPlacementStage: placementEnd is not null,
            placementTournamentEndDate: Date(placementEnd),
            placementTournamentCancelled: cancelled,
            placementOfficial: placementOfficial,
            placementStale: stale,
            finaleDate: Date(finaleDate),
            finaleOfficial: finaleOfficial,
            latestStageEndDate: Date(latestStageEnd));

        // Act
        var checks = SeriesPayoutSettlement.Check(series, year);

        // Assert
        if (expectedKind is null)
        {
            checks.ShouldBeEmpty();
            return;
        }

        var check = checks.ShouldHaveSingleItem();
        check.Kind.ShouldBe(ReadinessCheckKind.FromName(expectedKind));
        check.SubjectId.ShouldBe(series.SeriesId.Value.ToString());
        check.SubjectName.ShouldBe(series.SeriesName);
        check.Details.ShouldHaveSingleItem().Step?.ToString().ShouldBe(expectedStep);
    }

    [Fact(DisplayName = "Check should still require the Placement Round to settle when no prize fund is entered")]
    public void Check_ShouldRequirePlacement_WhenNoPrizeFund()
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(placementOfficial: false, prizeFundPositions: []);

        // Act
        var checks = SeriesPayoutSettlement.Check(series, 2026);

        // Assert
        checks.ShouldHaveSingleItem().Kind.ShouldBe(ReadinessCheckKind.SeriesPayoutNotSettled);
    }

    [Fact(DisplayName = "PayoutDate should use the Finale date for positions the Finale settles and the Placement end date for the rest, as SettledBy says")]
    public void PayoutDate_ShouldFollowSettledBy()
    {
        // Arrange
        var placementEnd = new DateOnly(2026, 12, 13);
        var finale = new DateOnly(2027, 1, 9);
        var series = SeriesPayoutFactsFactory.Create(
            placementTournamentEndDate: placementEnd, finalistCount: 4, finaleDate: finale, prizeFundPositions: [1, 2, 3, 4, 5, 6, 7, 8]);

        // Act
        var dates = series.PrizeFundPositions.ToDictionary(p => p, p => SeriesPayoutSettlement.PayoutDate(series, p));

        // Assert
        foreach (var (position, date) in dates)
        {
            var expected = SeriesPayoutRules.SettledBy(position, 4) == PayoutStep.Finale ? finale : placementEnd;
            date.ShouldBe(expected);
            SeriesPayoutSettlement.StepFor(series, position).ShouldBe(SeriesPayoutRules.SettledBy(position, 4));
        }
    }

    [Theory(DisplayName = "PayoutDate should fall back to the Finale date, else the latest stage end date, when the Placement Round is missing or cancelled")]
    [InlineData(false, "2027-01-09", "2027-01-09", TestDisplayName = "No Placement stage, with a Finale")]
    [InlineData(true, null, "2026-11-08", TestDisplayName = "Cancelled Placement, no Finale")]
    public void PayoutDate_ShouldFallBack_WhenPlacementUnusable(bool cancelled, string? finaleDate, string expected)
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(
            hasPlacementStage: cancelled,
            placementTournamentEndDate: new DateOnly(2026, 11, 8),
            placementTournamentCancelled: cancelled,
            finaleDate: Date(finaleDate),
            latestStageEndDate: new DateOnly(2026, 11, 8));

        // Act
        var date = SeriesPayoutSettlement.PayoutDate(series, position: 6);

        // Assert
        date.ShouldBe(Date(expected));
    }

    [Fact(DisplayName = "Check should return no check for a year the Series pays nothing in")]
    public void Check_ShouldReturnNothing_WhenSeriesPaysNothingInYear()
    {
        // Arrange
        var series = SeriesPayoutFactsFactory.Create(placementOfficial: false, placementTournamentEndDate: new DateOnly(2026, 10, 4));

        // Act
        var checks = SeriesPayoutSettlement.Check(series, 2025);

        // Assert
        checks.ShouldBeEmpty();
    }
}
