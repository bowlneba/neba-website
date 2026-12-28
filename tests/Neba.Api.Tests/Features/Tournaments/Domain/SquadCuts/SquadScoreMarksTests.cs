using Neba.Api.Features.Tournaments.Domain.SquadCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.SquadCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class SquadScoreMarksTests
{
    private static Standing Bowler(params int[] scores)
        => StandingFactory.Create(games: CompetitorGamesFactory.Create(scores: scores).Games);

    [Fact(DisplayName = "For gives pins over or under 200 a game")]
    public void For_ShouldGiveOverUnder_WhenBowlerHasScores()
    {
        // Arrange
        var over = Bowler(250, 180);
        var under = Bowler(150);
        var squad = SquadStandingsFactory.Create(finished: [over, under]);

        // Act
        var result = SquadScoreMarks.For(squad);

        // Assert
        result[over.CompetitorId].OverUnder.ShouldBe(30);
        result[under.CompetitorId].OverUnder.ShouldBe(-50);
    }

    [Fact(DisplayName = "For gives no marks to a bowler with no scores")]
    public void For_ShouldGiveNoMarks_WhenBowlerHasNoScores()
    {
        // Arrange
        var bowler = Bowler();
        var squad = SquadStandingsFactory.Create(finished: [], didNotFinish: [bowler]);

        // Act
        var marks = SquadScoreMarks.For(squad)[bowler.CompetitorId];

        // Assert
        marks.OverUnder.ShouldBeNull();
        marks.HighGames.ShouldBeEmpty();
        marks.BigBlockGames.ShouldBeEmpty();
    }

    [Fact(DisplayName = "For marks everyone tied for a game's high score")]
    public void For_ShouldMarkEveryoneTied_WhenHighGameIsShared()
    {
        // Arrange
        var first = Bowler(250, 200);
        var second = Bowler(250, 210);
        var squad = SquadStandingsFactory.Create(finished: [first, second]);

        // Act
        var result = SquadScoreMarks.For(squad);

        // Assert
        result[first.CompetitorId].HighGames.ShouldBe([1]);
        result[second.CompetitorId].HighGames.ShouldBe([1, 2]);
    }

    [Fact(DisplayName = "For gives the high game to a bowler who did not finish")]
    public void For_ShouldMarkHighGame_WhenBowlerDidNotFinish()
    {
        // Arrange
        var finisher = Bowler(200, 200);
        var withdrawn = Bowler(279);
        var squad = SquadStandingsFactory.Create(finished: [finisher], didNotFinish: [withdrawn]);

        // Act
        var result = SquadScoreMarks.For(squad);

        // Assert
        result[withdrawn.CompetitorId].HighGames.ShouldBe([1]);
        result[finisher.CompetitorId].HighGames.ShouldBe([2]);
    }

    [Theory(DisplayName = "For marks a block of 800 only in games 1-3, 4-6 and so on")]
    [InlineData(new[] { 270, 270, 260, 100, 100 }, new[] { 1, 2, 3 }, TestDisplayName = "Games 1-3")]
    [InlineData(new[] { 100, 270, 270, 270, 100 }, new int[0], TestDisplayName = "Games 2-4 do not count")]
    [InlineData(new[] { 270, 270, 260, 300 }, new[] { 1, 2, 3 }, TestDisplayName = "A fourth game is not a block")]
    [InlineData(new[] { 100, 100, 100, 267, 267, 266 }, new[] { 4, 5, 6 }, TestDisplayName = "Games 4-6")]
    [InlineData(new[] { 267, 267, 265 }, new int[0], TestDisplayName = "799 falls short")]
    public void For_ShouldMarkBigBlocks_WhenAFullBlockReaches800(int[] scores, int[] expected)
    {
        // Arrange
        var bowler = Bowler(scores);
        var squad = SquadStandingsFactory.Create(finished: [bowler]);

        // Act
        var result = SquadScoreMarks.For(squad);

        // Assert
        result[bowler.CompetitorId].BigBlockGames.ShouldBe(expected);
    }

    [Fact(DisplayName = "For marks no block when one of its games is missing")]
    public void For_ShouldMarkNoBlock_WhenAGameIsMissing()
    {
        // Arrange
        var bowler = StandingFactory.Create(games: [new GameScore(1, 300), new GameScore(3, 300), new GameScore(4, 300)]);
        var squad = SquadStandingsFactory.Create(finished: [bowler]);

        // Act
        var result = SquadScoreMarks.For(squad);

        // Assert
        result[bowler.CompetitorId].BigBlockGames.ShouldBeEmpty();
    }
}
