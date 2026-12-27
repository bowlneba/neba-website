using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.Website.Tests.Tournaments.Detail.Scores;

[UnitTest]
[Component("Website.Tournaments.Scores")]
public sealed class SquadStandingsTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<SquadStandings> Render(SquadSheetViewModel squad)
        => _ctx.Render<SquadStandings>(parameters => parameters.Add(c => c.Squad, squad));

    [Fact(DisplayName = "The cut line should follow the row it is placed after, in both layouts")]
    public void Render_ShouldPlaceCutLine()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(
            finished: ScoreRowViewModelFactory.Bogus(3, seed: 4110),
            cutScore: 1000,
            cutAfter: 1);

        // Act
        var cut = Render(squad);

        // Assert
        var tableRows = cut.FindAll("tbody tr");
        tableRows[2].ClassList.ShouldContain("scores__cut");
        tableRows[2].TextContent.Trim().ShouldBe("Cut 1000");
        cut.FindAll(".scores__rows > li")[2].ClassList.ShouldContain("scores__cut");
    }

    [Theory(DisplayName = "A shortened list should stop below the cut, or after ten with no cut")]
    [InlineData(1, 7, TestDisplayName = "cut after the second")]
    [InlineData(-1, 10, TestDisplayName = "no cut")]
    public async Task TopOnly_ShouldShowTheRest_WhenAsked(int cutAfter, int shown)
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(
            finished: ScoreRowViewModelFactory.Bogus(12, seed: 4111),
            didNotFinish: ScoreRowViewModelFactory.Bogus(1, seed: 4112),
            cutScore: cutAfter < 0 ? null : 1000,
            cutAfter: cutAfter);
        var cut = _ctx.Render<SquadStandings>(parameters => parameters
            .Add(c => c.Squad, squad)
            .Add(c => c.TopOnly, true));
        cut.FindAll("tbody th[scope='row']").Count.ShouldBe(shown);

        // Act
        var button = cut.FindAll("button.show-all").ShouldHaveSingleItem();
        button.TextContent.Trim().ShouldBe("Show all 13 bowlers");
        await button.ClickAsync(new());

        // Assert
        cut.FindAll("tbody th[scope='row']").Count.ShouldBe(13);
        cut.Find("button.show-all").TextContent.Trim().ShouldBe("Show fewer bowlers");
    }

    [Fact(DisplayName = "There should be no cut line when none is placed")]
    public void Render_ShouldHaveNoCutLine_WhenNone()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(cutAfter: -1);

        // Act
        var cut = Render(squad);

        // Assert
        cut.FindAll(".scores__cut").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A badge should show its letters and say the side cut's name")]
    public void Render_ShouldShowBadge()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(finished:
        [
            ScoreRowViewModelFactory.Create(badge: SideCutBadgeFactory.Create())
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        var badge = cut.Find("table .scores__badge");
        badge.GetAttribute("style").ShouldBe("background:#A7E3A1");
        badge.QuerySelector("[aria-hidden]")!.TextContent.ShouldBe("SS");
        badge.QuerySelector(".sr-only")!.TextContent.ShouldBe("Super Senior");
    }

    [Fact(DisplayName = "An advanced bowler should be marked")]
    public void Render_ShouldMarkAdvanced()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(finished:
        [
            ScoreRowViewModelFactory.Create(advancedOn: "Advanced on Sat 9 AM")
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.Find("table .scores__advanced").TextContent.ShouldBe("Advanced on Sat 9 AM");
    }

    [Fact(DisplayName = "Bowlers who did not finish should be grouped under their own heading")]
    public void Render_ShouldGroupNonFinishers()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(didNotFinish: [ScoreRowViewModelFactory.Create(bowlerName: "Short")]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.Find("tr.scores__group").TextContent.Trim().ShouldBe("Did not finish");
        cut.Find("tr.scores__dnf .scores__bowler").TextContent.Trim().ShouldBe("Short");
        cut.Find("li.scores__group").TextContent.ShouldBe("Did not finish");
    }

    [Fact(DisplayName = "A game with no score should be said on the phone, and the grid follow the game count")]
    public void Render_ShouldSayMissingGameOnPhone()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(finished:
        [
            ScoreRowViewModelFactory.Create(games:
            [
                ScoreCellViewModelFactory.Create(),
                ScoreCellViewModelFactory.Empty(),
                ScoreCellViewModelFactory.Create(190)
            ])
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.Find(".scores__games").GetAttribute("style").ShouldBe("--games:3");
        cut.FindAll(".scores__games dd")[1].QuerySelector(".sr-only")!.TextContent.ShouldBe("no score");
    }

    [Fact(DisplayName = "A bowler with no scores should not open on the phone")]
    public void Render_ShouldNotOpen_WhenNoScores()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(
            finished: [],
            didNotFinish: [ScoreRowViewModelFactory.Create(hasScores: false)]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.FindAll("details").ShouldBeEmpty();
        cut.Find(".scores__rows div.scores__head").TextContent.ShouldContain(ScoreRowViewModelFactory.ValidBowlerName);
    }

    [Fact(DisplayName = "Highlights should be colored and also said")]
    public void Render_ShouldMarkHighlights()
    {
        // Arrange
        var squad = SquadSheetViewModelFactory.Create(finished:
        [
            ScoreRowViewModelFactory.Create(games:
            [
                ScoreCellViewModelFactory.Create(300, isSquadHigh: true, isPerfect: true, inBigBlock: true),
                ScoreCellViewModelFactory.Create(250, isSquadHigh: true)
            ])
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        var cells = cut.FindAll("tbody td");
        cells[1].ClassList.ShouldBe(["scores__perfect", "scores__block"]);
        cells[1].TextContent.ShouldContain(", high game");
        cells[1].TextContent.ShouldContain(", in a block of 800 or more");
        cells[2].ClassList.ShouldBe(["scores__high"]);
    }
}