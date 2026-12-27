using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Help;
using Neba.Website.Server.Tournaments.Detail.Scores;

namespace Neba.Website.Tests.Tournaments.Detail.Scores;

[UnitTest]
[Component("Website.Tournaments.Scores")]
public sealed class SquadScoresSectionTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public SquadScoresSectionTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose() => _ctx.Dispose();

    private static SquadScoresViewModel Scores()
        => SquadScoresViewModelFactory.Create(
        [
            SquadSheetViewModelFactory.Create(id: "one", label: "Sat 9 AM"),
            SquadSheetViewModelFactory.Create(id: "two", label: "Sat 1 PM"),
            SquadSheetViewModelFactory.Create(id: "three", label: "Sun 9 AM", finished: [])
        ]);

    private IRenderedComponent<SquadScoresSection> Render(string? selected = null, bool isUnfinished = false)
        => _ctx.Render<SquadScoresSection>(parameters => parameters
            .Add(c => c.Scores, Scores())
            .Add(c => c.SelectedSquadId, selected)
            .Add(c => c.IsUnfinished, isUnfinished)
            .Add(c => c.OnSquadSelected, _ => { }));

    private static string Pressed(IRenderedComponent<SquadScoresSection> cut)
        => cut.Find(".scores__picker button[aria-pressed='true']").TextContent;

    [Theory(DisplayName = "The named squad should show, else the latest with scores")]
    [InlineData(null, "Sat 1 PM", TestDisplayName = "none named")]
    [InlineData("one", "Sat 9 AM", TestDisplayName = "named")]
    [InlineData("nope", "Sat 1 PM", TestDisplayName = "unknown")]
    public void Render_ShouldSelectSquad(string? selected, string expected)
    {
        // Arrange

        // Act
        var cut = Render(selected);

        // Assert
        Pressed(cut).ShouldBe(expected);
    }

    [Fact(DisplayName = "A squad with no scores should say so")]
    public void Render_ShouldSayNoScores_ForAnEmptySquad()
    {
        // Arrange

        // Act
        var cut = Render("three");

        // Assert
        cut.Find(".scores__note").TextContent.ShouldBe("No scores yet for this squad.");
        cut.FindAll("table").ShouldBeEmpty();
    }

    [Theory(DisplayName = "The squad-cuts-only note should show while the tournament is unfinished")]
    [InlineData(true, 1, TestDisplayName = "unfinished")]
    [InlineData(false, 0, TestDisplayName = "finished")]
    public void Render_ShouldShowNote_OnlyWhileUnfinished(bool isUnfinished, int expected)
    {
        // Arrange

        // Act
        var cut = Render(isUnfinished: isUnfinished);

        // Assert
        cut.FindAll(".scores__note").Count.ShouldBe(expected);
    }

    [Fact(DisplayName = "The summary should name the spots and a tie at the cut")]
    public void Render_ShouldShowSummary()
    {
        // Arrange
        var scores = SquadScoresViewModelFactory.Create([SquadSheetViewModelFactory.Create(
            summary: SquadSummaryViewModelFactory.Create("93 entries", "5 spots", "7 advance"),
            cutScore: 1078)]);

        // Act
        var cut = _ctx.Render<SquadScoresSection>(parameters => parameters
            .Add(c => c.Scores, scores)
            .Add(c => c.OnSquadSelected, _ => { }));

        // Assert
        var text = string.Join(' ', cut.Find(".scores__summary").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        text.ShouldBe("93 entries, 5 spots. 7 advance because of a tie at 1078.");
    }
}