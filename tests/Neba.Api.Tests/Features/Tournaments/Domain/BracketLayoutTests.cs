using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class BracketLayoutTests
{
    [Theory(DisplayName = "SeedOrder returns standard bracket order")]
    [InlineData(2, new[] { 1, 2 }, TestDisplayName = "Size 2")]
    [InlineData(4, new[] { 1, 4, 2, 3 }, TestDisplayName = "Size 4")]
    [InlineData(8, new[] { 1, 8, 4, 5, 2, 7, 3, 6 }, TestDisplayName = "Size 8")]
    [InlineData(16, new[] { 1, 16, 8, 9, 4, 13, 5, 12, 2, 15, 7, 10, 3, 14, 6, 11 }, TestDisplayName = "Size 16")]
    public void SeedOrder_ShouldReturnStandardOrder_ForSize(int size, int[] expected)
    {
        // Arrange & Act
        var order = BracketLayout.SeedOrder(size);

        // Assert
        order.ShouldBe(expected);
    }

    [Theory(DisplayName = "OpeningPairs leaves out the seeds with a bye")]
    [InlineData(6, new[] { 4, 5, 3, 6 }, TestDisplayName = "Field of 6")]
    [InlineData(8, new[] { 1, 8, 4, 5, 2, 7, 3, 6 }, TestDisplayName = "Field of 8")]
    [InlineData(12, new[] { 8, 9, 5, 12, 7, 10, 6, 11 }, TestDisplayName = "Field of 12")]
    public void OpeningPairs_ShouldSkipByes_ForFieldSize(int fieldSize, int[] expected)
    {
        // Arrange & Act
        var pairs = BracketLayout.OpeningPairs(fieldSize);

        // Assert
        pairs.SelectMany(pair => new[] { pair.Higher, pair.Lower }).ShouldBe(expected);
    }

    [Theory(DisplayName = "Rounds follows play-ins with full rounds")]
    [InlineData(2, new[] { 2 }, TestDisplayName = "Field of 2")]
    [InlineData(6, new[] { 6, 4, 2 }, TestDisplayName = "Field of 6")]
    [InlineData(16, new[] { 16, 8, 4, 2 }, TestDisplayName = "Field of 16")]
    [InlineData(40, new[] { 40, 32, 16, 8, 4, 2 }, TestDisplayName = "Field of 40")]
    public void Rounds_ShouldFollowPlayInsWithFullRounds(int fieldSize, int[] expected)
    {
        // Arrange & Act
        var rounds = BracketLayout.Rounds(fieldSize);

        // Assert
        rounds.ShouldBe(expected);
    }

    [Theory(DisplayName = "BowlersInRound counts only the play-in bowlers in the opening round")]
    [InlineData(12, 12, 8, TestDisplayName = "Play-ins of 12")]
    [InlineData(8, 12, 8, TestDisplayName = "First full round of 12")]
    [InlineData(56, 56, 48, TestDisplayName = "Play-ins of 56")]
    [InlineData(16, 16, 16, TestDisplayName = "Opening round of 16")]
    public void BowlersInRound_ShouldCountOnlyPlayIns_ForOpeningRound(int round, int fieldSize, int expected)
    {
        // Arrange & Act
        var bowlers = BracketLayout.BowlersInRound(round, fieldSize);

        // Assert
        bowlers.ShouldBe(expected);
    }

    [Theory(DisplayName = "ByeCount matches the Software's rules")]
    [InlineData(6, 2, TestDisplayName = "6")]
    [InlineData(12, 4, TestDisplayName = "12")]
    [InlineData(24, 8, TestDisplayName = "24")]
    [InlineData(40, 24, TestDisplayName = "40")]
    [InlineData(48, 16, TestDisplayName = "48")]
    [InlineData(56, 8, TestDisplayName = "56")]
    [InlineData(64, 0, TestDisplayName = "64")]
    public void ByeCount_ShouldMatchSoftwareRules(int fieldSize, int expected)
    {
        // Arrange & Act
        var byes = BracketLayout.ByeCount(fieldSize);

        // Assert
        byes.ShouldBe(expected);
    }

    [Theory(DisplayName = "IsSupportedFieldSize accepts only the Software's field sizes")]
    [InlineData(2, true, TestDisplayName = "2")]
    [InlineData(10, false, TestDisplayName = "10")]
    [InlineData(64, true, TestDisplayName = "64")]
    [InlineData(128, false, TestDisplayName = "128")]
    public void IsSupportedFieldSize_ShouldMatchKnownSizes(int fieldSize, bool expected)
    {
        // Arrange & Act
        var supported = BracketLayout.IsSupportedFieldSize(fieldSize);

        // Assert
        supported.ShouldBe(expected);
    }
}
