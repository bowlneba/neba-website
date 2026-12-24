using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Tests.Tournaments.Detail.Lanes;

[UnitTest]
[Component("Website.Tournaments.Lanes")]
public sealed class LaneSquadTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<LaneSquad> Render(LaneSquadViewModel squad, bool isOpen = true, Action? onToggle = null)
        => _ctx.Render<LaneSquad>(parameters => parameters
            .Add(c => c.Squad, squad)
            .Add(c => c.Label, "Up next")
            .Add(c => c.IsOpen, isOpen)
            .Add(c => c.ChangedRows, new HashSet<(string SquadId, LaneRowViewModel Row)>
            {
                (squad.Id, LaneRowViewModelFactory.Create(spotLetter: "B", bowlerName: "Jane Doe"))
            })
            .Add(c => c.OnToggle, () => onToggle?.Invoke()));

    [Fact(DisplayName = "An open squad should list its bowlers by pair of lanes")]
    public void Render_ShouldGroupBowlersByPair_WhenOpen()
    {
        // Arrange
        var squad = LaneSquadViewModelFactory.Create(rows:
        [
            LaneRowViewModelFactory.Create(pairStart: 5, spotLetter: "A", bowlerName: "John Smith"),
            LaneRowViewModelFactory.Create(spotLetter: "B", bowlerName: "Jane Doe")
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.FindAll("h4").Select(h => h.TextContent).ShouldBe(["Lanes 5-6", "Lanes 11-12"]);
        cut.FindAll(".lane-squad__name").Select(n => n.TextContent).ShouldBe(["John Smith", "Jane Doe"]);
        cut.Find("button").GetAttribute("aria-expanded").ShouldBe("true");
    }

    [Fact(DisplayName = "Only the rows that just changed should be highlighted")]
    public void Render_ShouldHighlightChangedRows()
    {
        // Arrange
        var squad = LaneSquadViewModelFactory.Create(rows:
        [
            LaneRowViewModelFactory.Create(spotLetter: "A", bowlerName: "John Smith"),
            LaneRowViewModelFactory.Create(spotLetter: "B", bowlerName: "Jane Doe")
        ]);

        // Act
        var cut = Render(squad);

        // Assert
        cut.FindAll(".lane-squad__row--new .lane-squad__name").ShouldHaveSingleItem().TextContent.ShouldBe("Jane Doe");
    }

    [Fact(DisplayName = "A closed squad should show its heading and label but no bowlers")]
    public void Render_ShouldHideBowlers_WhenClosed()
    {
        // Arrange
        var squad = LaneSquadViewModelFactory.Create();

        // Act
        var cut = Render(squad, isOpen: false);

        // Assert
        cut.Find("button").GetAttribute("aria-expanded").ShouldBe("false");
        cut.Find(".lane-squad__time").TextContent.ShouldBe("Saturday, October 4, 9:00 AM");
        cut.Find(".lane-squad__label").TextContent.ShouldBe("Up next");
        cut.FindAll(".lane-squad__row").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A squad with no lanes should say so")]
    public void Render_ShouldSayNoLanes_WhenSquadIsEmpty()
    {
        // Arrange
        var squad = LaneSquadViewModelFactory.Create(rows: []);

        // Act
        var cut = Render(squad);

        // Assert
        cut.Find(".lane-squad__none").TextContent.ShouldBe("No lanes assigned yet.");
    }

    [Fact(DisplayName = "The heading button should ask the parent to open or close the squad")]
    public async Task Click_ShouldRaiseOnToggle()
    {
        // Arrange
        var toggled = 0;
        var cut = Render(LaneSquadViewModelFactory.Create(), onToggle: () => toggled++);

        // Act
        await cut.Find("button").ClickAsync(new());

        // Assert
        toggled.ShouldBe(1);
    }
}
