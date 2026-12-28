using System.Globalization;

using Neba.Api.Features.Tournaments.Domain.SquadCuts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain.SquadCuts;

[UnitTest]
[Component("Tournaments")]
public sealed class IndividualSquadCutCalculatorTests
{
    private readonly IndividualSquadCutCalculator _calculator = new();

    private static Ulid Id(int number) => Ulid.Parse($"01000000000000000000000{number:000}", CultureInfo.InvariantCulture);

    private static CompetitorGames Bowler(int number, params int[] scores)
        => CompetitorGamesFactory.Create(Id(number), scores);

    [Fact(DisplayName = "Calculate advances everyone tied at the cut score")]
    public void Calculate_ShouldAdvanceEveryoneTied_WhenTieAtTheCut()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 250, 250), Bowler(2, 200, 200), Bowler(3, 210, 190), Bowler(4, 150, 150)]);

        // Act
        var result = _calculator.Calculate([squad], 2, 2m).Single();

        // Assert
        result.Entries.ShouldBe(4);
        result.Spots.ShouldBe(2);
        result.Advancing.ShouldBe(3);
        result.CutScore.ShouldBe(400);
        result.Finished.Where(s => s.Advances).Select(s => s.CompetitorId).ShouldBe([Id(1), Id(3), Id(2)]);
    }

    [Fact(DisplayName = "Calculate ranks finishers by total even when one has an extra game")]
    public void Calculate_ShouldRankByTotal_WhenAFinisherHasAnExtraGame()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 200, 200, 10), Bowler(2, 250, 250)]);

        // Act
        var result = _calculator.Calculate([squad], 2, 2m).Single();

        // Assert
        result.CutScore.ShouldBe(500);
        result.Finished.Where(s => s.Advances).Select(s => s.CompetitorId).ShouldBe([Id(2)]);
    }

    [Fact(DisplayName = "Calculate orders equal totals by high game, then next high game")]
    public void Calculate_ShouldOrderByHighGames_WhenTotalsTie()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 200, 200, 200), Bowler(2, 250, 180, 170), Bowler(3, 250, 190, 160)]);

        // Act
        var result = _calculator.Calculate([squad], 3, null).Single();

        // Assert
        result.Finished.Select(s => s.CompetitorId).ShouldBe([Id(3), Id(2), Id(1)]);
    }

    [Fact(DisplayName = "Calculate keeps the incoming order for bowlers with the same games")]
    public void Calculate_ShouldKeepIncomingOrder_WhenFullyTied()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(2, 200, 210), Bowler(1, 210, 200)]);

        // Act
        var result = _calculator.Calculate([squad], 2, null).Single();

        // Assert
        result.Finished.Select(s => s.CompetitorId).ShouldBe([Id(2), Id(1)]);
    }

    [Theory(DisplayName = "Calculate counts a repeat qualifier's spot without moving the later cut")]
    [InlineData(280, TestDisplayName = "leads the later squad")]
    [InlineData(230, TestDisplayName = "inside the cut, not leading")]
    public void Calculate_ShouldNotMoveTheCut_WhenARepeatQualifierIsInside(int repeatScore)
    {
        // Arrange
        var first = SquadFieldFactory.Create(scored: [Bowler(1, 250), Bowler(2, 200)]);
        var second = SquadFieldFactory.Create(
            scored: [Bowler(1, repeatScore), Bowler(3, 240), Bowler(4, 220), Bowler(5, 180)]);

        // Act
        var result = _calculator.Calculate([first, second], 1, 2m)[1];

        // Assert
        result.Spots.ShouldBe(2);
        result.Advancing.ShouldBe(2);
        result.CutScore.ShouldBe(Math.Min(repeatScore, 240));
        result.Finished.Single(s => s.CompetitorId == Id(4)).Advances.ShouldBeFalse();
        var repeat = result.Finished.Single(s => s.CompetitorId == Id(1));
        repeat.Advances.ShouldBeTrue();
        repeat.AdvancedInSquadId.ShouldBe(first.SquadId);
    }

    [Fact(DisplayName = "Calculate names the first squad a bowler advanced from")]
    public void Calculate_ShouldNameTheFirstSquad_WhenABowlerAdvancesMoreThanOnce()
    {
        // Arrange
        var first = SquadFieldFactory.Create(scored: [Bowler(1, 250)]);
        var second = SquadFieldFactory.Create(scored: [Bowler(1, 260)]);
        var third = SquadFieldFactory.Create(scored: [Bowler(2, 270), Bowler(1, 190)]);

        // Act
        var result = _calculator.Calculate([first, second, third], 1, 2m)[2];

        // Assert
        var repeat = result.Finished.Single(s => s.CompetitorId == Id(1));
        repeat.Advances.ShouldBeFalse();
        repeat.AdvancedInSquadId.ShouldBe(first.SquadId);
    }

    [Fact(DisplayName = "Calculate gives one spot when the squad is smaller than the ratio")]
    public void Calculate_ShouldGiveOneSpot_WhenSquadIsSmallerThanTheRatio()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 250), Bowler(2, 200)]);

        // Act
        var result = _calculator.Calculate([squad], 1, 8m).Single();

        // Assert
        result.Spots.ShouldBe(1);
        result.Advancing.ShouldBe(1);
        result.CutScore.ShouldBe(250);
    }

    [Fact(DisplayName = "Calculate advances everyone eligible when there are more spots than finishers")]
    public void Calculate_ShouldAdvanceAll_WhenFewerEligibleThanSpots()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(
            paidCompetitors: [Id(2), Id(3), Id(4)],
            scored: [Bowler(1, 250), Bowler(2, 200)]);

        // Act
        var result = _calculator.Calculate([squad], 1, 1m).Single();

        // Assert
        result.Spots.ShouldBe(4);
        result.Advancing.ShouldBe(2);
        result.CutScore.ShouldBe(200);
    }

    [Fact(DisplayName = "Calculate keeps a bowler short of games out of the cut, even with a higher total")]
    public void Calculate_ShouldNotAdvanceNonFinisher_WhenTotalIsAboveTheCut()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 300, 300), Bowler(2, 100, 100, 100)]);

        // Act
        var result = _calculator.Calculate([squad], 3, 2m).Single();

        // Assert
        result.CutScore.ShouldBe(300);
        result.Finished.Single().CompetitorId.ShouldBe(Id(2));
        var unfinished = result.DidNotFinish.Single();
        unfinished.CompetitorId.ShouldBe(Id(1));
        unfinished.Advances.ShouldBeFalse();
    }

    [Fact(DisplayName = "Calculate counts a paid bowler with no scores as an entry who did not finish")]
    public void Calculate_ShouldCountPaidBowlerWithoutScores()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(paidCompetitors: [Id(1), Id(9)], scored: [Bowler(1, 250), Bowler(2, 200)]);

        // Act
        var result = _calculator.Calculate([squad], 1, 1.5m).Single();

        // Assert
        result.Entries.ShouldBe(3);
        result.Spots.ShouldBe(2);
        result.DidNotFinish.Single().CompetitorId.ShouldBe(Id(9));
        result.DidNotFinish.Single().Total.ShouldBe(0);
    }

    [Theory(DisplayName = "Calculate takes the most games bowled when games per squad is unknown")]
    [InlineData(null, TestDisplayName = "unknown games per squad")]
    [InlineData((short)4, TestDisplayName = "four-game squad")]
    public void Calculate_ShouldFinishFourGames(short? gamesPerSquad)
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 200, 200, 200, 200), Bowler(2, 300, 300, 300)]);

        // Act
        var result = _calculator.Calculate([squad], gamesPerSquad, 2m).Single();

        // Assert
        result.GamesPerSquad.ShouldBe(4);
        result.Finished.Single().CompetitorId.ShouldBe(Id(1));
        result.DidNotFinish.Single().CompetitorId.ShouldBe(Id(2));
    }

    [Fact(DisplayName = "Calculate draws no cut without a ratio")]
    public void Calculate_ShouldHaveNoCut_WhenNoRatio()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 250), Bowler(2, 200)]);

        // Act
        var result = _calculator.Calculate([squad], 1, null).Single();

        // Assert
        result.Spots.ShouldBeNull();
        result.Advancing.ShouldBeNull();
        result.CutScore.ShouldBeNull();
        result.Finished.ShouldAllBe(s => !s.Advances);
    }

    [Fact(DisplayName = "Calculate marks nobody when no bowler has every game")]
    public void Calculate_ShouldMarkNobody_WhenNobodyIsComplete()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(scored: [Bowler(1, 250), Bowler(2, 200)]);

        // Act
        var result = _calculator.Calculate([squad], 5, 2m).Single();

        // Assert
        result.CutScore.ShouldBeNull();
        result.Spots.ShouldBeNull();
        result.Finished.Count.ShouldBe(2);
        result.Finished.ShouldAllBe(s => !s.Advances);
        result.DidNotFinish.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Calculate returns no standings for a squad with no scores")]
    public void Calculate_ShouldReturnNoStandings_WhenNoScores()
    {
        // Arrange
        var squad = SquadFieldFactory.Create(paidCompetitors: [Id(1), Id(2)], scored: []);

        // Act
        var result = _calculator.Calculate([squad], 5, 2m).Single();

        // Assert
        result.Entries.ShouldBe(2);
        result.GamesPerSquad.ShouldBe(5);
        result.Finished.ShouldBeEmpty();
        result.DidNotFinish.ShouldBeEmpty();
        result.CutScore.ShouldBeNull();
    }
}