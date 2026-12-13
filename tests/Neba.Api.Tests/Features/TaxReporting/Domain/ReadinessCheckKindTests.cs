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
    [InlineData("tinNotVerified", 7, TestDisplayName = "TIN not verified")]
    public void ReadinessCheckKind_ShouldKeepValues(string name, int value)
    {
        // Arrange & Act
        var kind = ReadinessCheckKind.FromName(name);

        // Assert
        kind.Value.ShouldBe(value);
        ReadinessCheckKind.List.Count.ShouldBe(8);
    }

    [Fact(DisplayName = "Only SeriesPlacementStale and TinNotVerified should be warnings")]
    public void IsWarning_ShouldBeTrueOnlyForWarningKinds()
    {
        // Arrange & Act
        var warnings = ReadinessCheckKind.List.Where(kind => kind.IsWarning).ToList();

        // Assert
        warnings.ShouldBe([ReadinessCheckKind.SeriesPlacementStale, ReadinessCheckKind.TinNotVerified], ignoreOrder: true);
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
            // "1099" names the form; it is not an amount.
            && !message.Replace("1099", string.Empty, StringComparison.Ordinal).Any(char.IsDigit));
    }
}