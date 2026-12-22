using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Samples;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsSample")]
public sealed class LaneAssignmentsSampleTests : IDisposable
{
    private const string Id = TournamentDetailResponseFactory.ValidId;

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<LaneAssignmentsSample> Render(string squadId)
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        return _ctx.Render<LaneAssignmentsSample>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.SquadId, squadId));
    }

    [Theory(DisplayName = "Should draw two lanes for each pair, and leave the spots no bowler fills open")]
    [InlineData("1", "42", "1 to 22", 22, 2, TestDisplayName = "The first squad")]
    [InlineData("3", "31", "1 to 16", 16, 1, TestDisplayName = "A shorter squad")]
    public void Render_ShouldDrawLanes_WhenSquadIsKnown(string squadId, string bowlers, string range, int lanes, int open)
    {
        // Arrange
        // Act
        var cut = Render(squadId);

        // Assert
        cut.FindAll("dd").Select(value => value.TextContent).ShouldBe([bowlers, range]);
        cut.FindAll(".pair h2").Select(heading => heading.TextContent)
            .ShouldBe(Enumerable.Range(1, lanes).Select(lane => $"Lane {lane}"));
        cut.FindAll(".pair .open").Count.ShouldBe(open);
        cut.FindAll(".pair mark").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should mark the bowlers whose names match the search, whatever the letter case")]
    public void Search_ShouldMarkMatches_WhenNameIsTyped()
    {
        // Arrange
        var cut = Render("1");

        // Act
        cut.Find("input[type='search']").Input("  dana ");

        // Assert
        var marked = cut.FindAll(".pair mark").Select(mark => mark.TextContent).ToList();
        marked.ShouldNotBeEmpty();
        marked.ShouldAllBe(name => name.StartsWith("Dana ", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "Should go to the first squad when the address names a squad there is not")]
    public void Render_ShouldGoToFirstSquad_WhenSquadIsUnknown()
    {
        // Arrange
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        // Act
        _ctx.Render<LaneAssignmentsSample>(parameters => parameters
            .Add(page => page.Id, Id)
            .Add(page => page.SquadId, "9"));

        // Assert
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith($"/tournaments/{Id}/portal/squads/1/lanes");
    }
}