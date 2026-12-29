using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class MatchTieTests
{
    [Fact(DisplayName = "Two bowlers on one total, one advancing, are tied")]
    public void Find_ShouldReturnBoth_WhenHeadToHeadIsTied()
    {
        // Arrange
        MatchCompetitorDefinition[] competitors = [Competitor(true, 210), Competitor(false, 210)];

        // Act
        var tied = MatchTie.Find(competitors);

        // Assert
        tied.ShouldBe(competitors.Select(c => c.BowlerId), ignoreOrder: true);
    }

    [Fact(DisplayName = "Two games that add to one total are tied")]
    public void Find_ShouldReturnBoth_WhenTotalsMatchOverDifferentGames()
    {
        // Arrange
        MatchCompetitorDefinition[] competitors = [Competitor(true, 200, 220), Competitor(false, 215, 205)];

        // Act
        var tied = MatchTie.Find(competitors);

        // Assert
        tied.ShouldBe(competitors.Select(c => c.BowlerId), ignoreOrder: true);
    }

    [Fact(DisplayName = "An eliminator tie at the cut returns only the cut total")]
    public void Find_ShouldReturnCutTotalOnly_WhenEliminatorTiesAtTheCut()
    {
        // Arrange
        var through = Competitor(true, 250);
        var cutWon = Competitor(true, 200);
        var cutOut = Competitor(false, 200);
        var out1 = Competitor(false, 180);

        // Act
        var tied = MatchTie.Find([through, cutWon, cutOut, out1]);

        // Assert
        tied.ShouldBe([cutWon.BowlerId, cutOut.BowlerId], ignoreOrder: true);
    }

    [Fact(DisplayName = "An equal total among those out is not a tie")]
    public void Find_ShouldReturnNothing_WhenOnlyThoseOutShareATotal()
    {
        // Arrange
        MatchCompetitorDefinition[] competitors =
            [Competitor(true, 250), Competitor(false, 180), Competitor(false, 180)];

        // Act
        var tied = MatchTie.Find(competitors);

        // Assert
        tied.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A forfeit is not a tie")]
    public void Find_ShouldReturnNothing_WhenOneForfeited()
    {
        // Arrange
        MatchCompetitorDefinition[] competitors =
        [
            Competitor(true, 210),
            MatchPlayDefinitionFactory.Competitor(forfeited: true, scores: [new(1, BowlerId.New(), 210)]),
        ];

        // Act
        var tied = MatchTie.Find(competitors);

        // Assert
        tied.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Competitors with no scores are not tied")]
    public void Find_ShouldReturnNothing_WhenNoScores()
    {
        // Arrange
        MatchCompetitorDefinition[] competitors = [Competitor(true), Competitor(false)];

        // Act
        var tied = MatchTie.Find(competitors);

        // Assert
        tied.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Different totals are not a tie")]
    public void Find_ShouldReturnNothing_WhenTotalsDiffer()
    {
        // Arrange
        MatchCompetitorDefinition[] competitors = [Competitor(true, 210), Competitor(false, 190)];

        // Act
        var tied = MatchTie.Find(competitors);

        // Assert
        tied.ShouldBeEmpty();
    }

    private static MatchCompetitorDefinition Competitor(bool won, params int[] games)
    {
        var bowler = BowlerId.New();

        return MatchPlayDefinitionFactory.Competitor(
            bowler, won, scores: [.. games.Select((score, i) => new MatchGameScoreDefinition((short)(i + 1), bowler, score))]);
    }
}
