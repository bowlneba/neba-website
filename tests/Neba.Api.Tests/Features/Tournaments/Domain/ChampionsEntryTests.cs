using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments")]
public sealed class ChampionsEntryTests
{
    private static readonly DateOnly LastChampions = new(2025, 12, 14);
    private static readonly DateOnly EndDate = new(2026, 10, 4);

    private static NebaTitle Won(DateOnly on) => new(on, on);

    [Theory(DisplayName = "A title since the last Tournament of Champions holds the entry")]
    [InlineData("2025-12-14", true, TestDisplayName = "Won the last Champions")]
    [InlineData("2026-03-01", true, TestDisplayName = "Won this year")]
    [InlineData("2025-11-01", false, TestDisplayName = "Already used")]
    [InlineData("2026-10-04", false, TestDisplayName = "This tournament itself")]
    public void HoldsEntry_ShouldLookSinceTheLastChampions(string won, bool expected)
    {
        // Arrange
        var titles = new[] { Won(DateOnly.Parse(won, System.Globalization.CultureInfo.InvariantCulture)) };

        // Act
        var holds = ChampionsEntry.HoldsEntry(titles, LastChampions, EndDate);

        // Assert
        holds.ShouldBe(expected);
    }

    [Theory(DisplayName = "A further title pays cash, except at the Tournament of Champions")]
    [InlineData("Singles", true)]
    [InlineData("Tournament of Champions", false)]
    public void PaysCash_ShouldDependOnTheType(string type, bool expected)
    {
        // Arrange
        var titles = new[] { Won(new DateOnly(2026, 3, 1)) };

        // Act
        var cash = ChampionsEntry.PaysCash(TournamentType.FromName(type), titles, LastChampions, EndDate);

        // Assert
        cash.ShouldBe(expected);
    }
}
