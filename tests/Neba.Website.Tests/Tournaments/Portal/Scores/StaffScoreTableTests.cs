using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Scores;
using Neba.Website.Server.Tournaments.Portal.Scores;

namespace Neba.Website.Tests.Tournaments.Portal.Scores;

[UnitTest]
[Component("Website.Tournaments.Portal.StaffScoreTable")]
public sealed class StaffScoreTableTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<StaffScoreTable> Render(SquadSheetViewModel squad)
        => _ctx.Render<StaffScoreTable>(parameters => parameters.Add(c => c.Squad, squad));

    [Fact(DisplayName = "Finishers should have a place in order, and the cut row should follow the last advancer")]
    public void Render_ShouldPlaceFinishersAndCut()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(
            cutScore: 1000,
            finished: ScoreRowViewModelFactory.Bogus(3, seed: 7410),
            cutAfter: 1);

        // Act
        var cut = Render(squad);

        // Assert
        var rows = cut.FindAll("tbody tr");
        rows.Count.ShouldBe(4);
        rows[2].ClassList.ShouldContain("cut");
        rows[2].TextContent.Trim().ShouldBe("Cut 1000");
        rows[0].Children[0].TextContent.Trim().ShouldBe("1");
        rows[3].Children[0].TextContent.Trim().ShouldBe("3");
    }

    [Fact(DisplayName = "A squad with no cut should have no cut row")]
    public void Render_ShouldHaveNoCutRow_WhenNoCut()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(cutAfter: -1);

        // Act
        var cut = Render(squad);

        // Assert
        cut.FindAll("tr.cut").ShouldBeEmpty();
        cut.FindAll("tr.group").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Bowlers who did not finish should be grouped with no place")]
    public void Render_ShouldGroupDidNotFinish()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(
            didNotFinish: [ScoreRowViewModelFactory.Create(hasScores: false)]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.Find("tr.group").TextContent.Trim().ShouldBe("Did not finish");
        var last = cut.FindAll("tbody tr")[^1];
        last.Children[0].TextContent.Trim().ShouldBeEmpty();
        last.TextContent.ShouldContain("no score");
    }

    [Fact(DisplayName = "Marks should color a game and say what they mean to a screen reader")]
    public void Render_ShouldMarkGames()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(gameCount: 3, finished:
        [
            ScoreRowViewModelFactory.Create(games:
            [
                ScoreCellViewModelFactory.Create(score: 300, isSquadHigh: true, isPerfect: true, inBigBlock: true),
                ScoreCellViewModelFactory.Create(score: 279, isSquadHigh: true, inBigBlock: true),
                ScoreCellViewModelFactory.Create(score: 221, inBigBlock: true)
            ])
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        var cells = cut.FindAll("td.game > span");
        cells[0].ClassList.ShouldContain("scores__perfect");
        cells[0].ClassList.ShouldNotContain("scores__high");
        cells[1].ClassList.ShouldContain("scores__high");
        cells.ShouldAllBe(cell => cell.ClassList.Contains("scores__block"));
        cells[1].TextContent.ShouldContain(", high game");
        cells[1].TextContent.ShouldContain(", in a block of 800 or more");
        cells[2].TextContent.ShouldNotContain(", high game");
    }

    [Fact(DisplayName = "A side cut and an earlier advance should show beside the name")]
    public void Render_ShouldShowBadgeAndAdvancedOn()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(finished:
        [
            ScoreRowViewModelFactory.Create(
                badge: SideCutBadgeFactory.Create(), advancedOn: "Advanced on Sat 9 AM")
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.Find(".sidecut .sr-only").TextContent.ShouldBe(SideCutBadgeFactory.Create().Name);
        cut.Find(".advanced").TextContent.ShouldBe("Advanced on Sat 9 AM");
    }

    [Fact(DisplayName = "Every bowler row should have one cell for each heading")]
    public void Render_ShouldHaveACellPerHeading()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(
            didNotFinish: [ScoreRowViewModelFactory.Create(hasScores: false)]);

        // Act
        var cut = Render(squad);

        // Assert
        var headings = cut.FindAll("thead th").Count;
        cut.FindAll("tbody tr:not(.group)").ShouldAllBe(row => row.Children.Length == headings);
    }
}