using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class ReadinessCheckKindTests
{
    [Theory(DisplayName = "ReadinessCheckKind should keep its values")]
    [InlineData("noThreshold", 0)]
    [InlineData("tournamentNotFinished", 1)]
    [InlineData("resultsNotRecorded", 2)]
    [InlineData("seriesWithoutPlacement", 3)]
    [InlineData("seriesPayoutNotSettled", 4)]
    [InlineData("seriesPlacementStale", 5)]
    [InlineData("skippedResultRows", 6)]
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
