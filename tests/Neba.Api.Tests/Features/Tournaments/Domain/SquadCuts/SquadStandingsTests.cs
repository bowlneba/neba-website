using Neba.Api.Features.Tournaments.Domain.SquadCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.SquadCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class SquadStandingsTests
{
    [Theory(DisplayName = "The cut line should go under the last finisher who advances")]
    [InlineData(new[] { true, true, false }, 1100, 2, TestDisplayName = "Between finishers")]
    [InlineData(new[] { true, true, true }, 1100, 3, TestDisplayName = "Everyone advances")]
    [InlineData(new[] { false, false, false }, 1100, null, TestDisplayName = "Nobody advances")]
    [InlineData(new[] { true, false, false }, null, null, TestDisplayName = "No cut")]
    public void RowsAboveCut_ShouldFollowTheLastAdvancer(bool[] advances, int? cutScore, int? expected)
    {
        // Arrange
        var standings = SquadStandingsFactory.Create(
            finished: [.. advances.Select(advance => StandingFactory.Create(advances: advance))]) with
        { CutScore = cutScore };

        // Act
        var result = standings.RowsAboveCut;

        // Assert
        result.ShouldBe(expected);
    }

    [Theory(DisplayName = "A squad is partly imported while nobody has every game")]
    [InlineData(4, true, TestDisplayName = "Nobody has every game")]
    [InlineData(5, false, TestDisplayName = "Someone has every game")]
    public void IsPartlyImported_ShouldFollowTheMostGames(int games, bool expected)
    {
        // Arrange
        var scores = CompetitorGamesFactory.Create(scores: [.. Enumerable.Repeat(200, games)]).Games;
        var standings = SquadStandingsFactory.Create(finished: [StandingFactory.Create(games: scores)]);

        // Act
        var result = standings.IsPartlyImported;

        // Assert
        result.ShouldBe(expected);
    }
}