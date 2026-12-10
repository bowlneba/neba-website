using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class ReadinessCheckKindTests
{
    [Theory(DisplayName = "ReadinessCheckKind should keep its values")]
    [InlineData("noThreshold", 0, TestDisplayName = "No threshold")]
    [InlineData("tournamentNotFinished", 1, TestDisplayName = "Tournament not finished")]
    [InlineData("resultsNotRecorded", 2, TestDisplayName = "Results not recorded")]
    [InlineData("seriesWithoutPlacement", 3, TestDisplayName = "Series without Placement")]
    [InlineData("seriesPayoutNotSettled", 4, TestDisplayName = "Series payout not settled")]
    [InlineData("seriesPlacementStale", 5, TestDisplayName = "Series Placement stale")]
    [InlineData("skippedResultRows", 6, TestDisplayName = "Skipped result rows")]
    public void ReadinessCheckKind_ShouldKeepValues(string name, int value)
    {
        // Arrange & Act
        var kind = ReadinessCheckKind.FromName(name);

        // Assert
        kind.Value.ShouldBe(value);
        ReadinessCheckKind.List.Count.ShouldBe(7);
    }

    [Fact(DisplayName = "Only SeriesPlacementStale should be a warning")]
    public void IsWarning_ShouldBeTrueOnlyForSeriesPlacementStale()
    {
        // Arrange & Act
        var warnings = ReadinessCheckKind.List.Where(kind => kind.IsWarning).ToList();

        // Assert
        warnings.ShouldHaveSingleItem().ShouldBe(ReadinessCheckKind.SeriesPlacementStale);
    }

    [Fact(DisplayName = "Every message should hold no placeholder, name or amount")]
    public void Message_ShouldHoldNoPlaceholderNameOrAmount()
    {
        // Arrange & Act
        var messages = ReadinessCheckKind.List.Select(kind => kind.Message).ToList();

        // Assert
        messages.ShouldAllBe(message => !string.IsNullOrWhiteSpace(message)
            && !message.Contains('{', StringComparison.Ordinal)
            && !message.Contains('$', StringComparison.Ordinal)
            && !message.Any(char.IsDigit));
    }
}