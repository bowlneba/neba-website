using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.TournamentPortalSidebar")]
public sealed class TournamentPortalSidebarTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public TournamentPortalSidebarTests()
    {
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new TournamentAreaCatalog(
        [
            TournamentAreaFactory.Create(name: "Pattern", group: "Before", path: "pattern", permission: Permissions.EditTournament),
            TournamentAreaFactory.Create(name: "Lanes", group: "During", path: "lanes", isPerSquad: true, permission: Permissions.ManageTournamentStatus),
            TournamentAreaFactory.Create(name: "Scores", group: "During", path: "scores", isPerSquad: true, permission: Permissions.ManageTournamentStatus, isPlaceholder: true),
        ]));
    }

    public void Dispose() => _ctx.Dispose();

    private void SignIn(params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);
    }

    private IRenderedComponent<TournamentPortalSidebar> Render(string areaPath = "", string? tournamentId = "abc")
        => _ctx.Render<TournamentPortalSidebar>(parameters => parameters
            .Add(sidebar => sidebar.TournamentId, tournamentId)
            .Add(sidebar => sidebar.AreaPath, areaPath));

    private static string[] Links(IRenderedComponent<TournamentPortalSidebar> cut)
        => [.. cut.FindAll("a").Select(link => link.GetAttribute("href")!)];

    [Fact(DisplayName = "Should group the areas in catalog order, below the overview")]
    public void Render_ShouldGroupAreas_WhenPersonHasAll()
    {
        // Arrange
        SignIn(Permissions.EditTournament, Permissions.ManageTournamentStatus);

        // Act
        var cut = Render();

        // Assert
        cut.Find("nav").GetAttribute("aria-label").ShouldBe("Tournament Portal");
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Before", "During"]);
        Links(cut).ShouldBe(
        [
            "/tournaments/abc/portal",
            "/tournaments/abc/portal/pattern",
            "/tournaments/abc/portal/lanes",
            "/tournaments/abc/portal/scores",
        ]);
        cut.Find("a[aria-current]").GetAttribute("href").ShouldBe("/tournaments/abc/portal");
    }

    [Fact(DisplayName = "An area in no group should come first, under Overview, with no heading")]
    public void Render_ShouldPutUngroupedAreaFirst_WithNoHeading()
    {
        // Arrange
        _ctx.Services.AddSingleton(new TournamentAreaCatalog(
        [
            TournamentAreaFactory.Create(name: "Pattern", group: "Before", path: "pattern", permission: Permissions.EditTournament),
            TournamentAreaFactory.Create(name: "Files", path: "files", permission: Permissions.EditTournament) with { Group = null },
        ]));
        SignIn(Permissions.EditTournament);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Before"]);
        Links(cut).ShouldBe(["/tournaments/abc/portal", "/tournaments/abc/portal/files", "/tournaments/abc/portal/pattern"]);
    }

    [Theory(DisplayName = "A team tournament should leave out the areas it has no use for")]
    [InlineData(true, 1, TestDisplayName = "Team: the overview alone")]
    [InlineData(false, 2, TestDisplayName = "Singles: the area too")]
    public void Render_ShouldFollowTheTeamRule(bool isTeamEvent, int links)
    {
        // Arrange
        _ctx.Services.AddSingleton(new TournamentAreaCatalog(
            [TournamentAreaFactory.Create(permission: Permissions.EditTournament, hiddenForTeams: true)]));
        SignIn(Permissions.EditTournament);

        // Act
        var cut = _ctx.Render<TournamentPortalSidebar>(parameters => parameters
            .Add(sidebar => sidebar.TournamentId, "abc")
            .Add(sidebar => sidebar.AreaPath, string.Empty)
            .Add(sidebar => sidebar.IsTeamEvent, isTeamEvent));

        // Assert
        Links(cut).Length.ShouldBe(links);
    }

    [Fact(DisplayName = "A person with one area should see that area and its group only")]
    public void Render_ShouldShowOneArea_WhenPersonHasOne()
    {
        // Arrange
        SignIn(Permissions.EditTournament);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Before"]);
        Links(cut).ShouldBe(["/tournaments/abc/portal", "/tournaments/abc/portal/pattern"]);
    }

    [Fact(DisplayName = "A person with only an overview permission should see the overview alone")]
    public void Render_ShouldShowOverviewAlone_WhenPersonHasNoArea()
    {
        // Arrange
        SignIn(Permissions.DeleteTournament);

        // Act
        var cut = Render();

        // Assert
        Links(cut).ShouldBe(["/tournaments/abc/portal"]);
        cut.FindAll("h2").ShouldBeEmpty();
    }

    [Fact(DisplayName = "On a squad's page, the area should be marked and the other squad areas should keep the squad")]
    public void Render_ShouldKeepSquad_WhenPageIsAboutOne()
    {
        // Arrange
        SignIn(Permissions.EditTournament, Permissions.ManageTournamentStatus);

        // Act
        var cut = Render("squads/7/lanes");

        // Assert
        cut.FindAll("a[aria-current]").ShouldHaveSingleItem().GetAttribute("href").ShouldBe("/tournaments/abc/portal/squads/7/lanes");
        Links(cut).ShouldContain("/tournaments/abc/portal/squads/7/scores");
        Links(cut).ShouldContain("/tournaments/abc/portal/pattern");
    }

    [Fact(DisplayName = "A sample area should be marked as a placeholder, with a note below the groups")]
    public void Render_ShouldMarkPlaceholder_WhenAreaIsNotReal()
    {
        // Arrange
        SignIn(Permissions.EditTournament, Permissions.ManageTournamentStatus);

        // Act
        var cut = Render();

        // Assert
        var marked = cut.FindAll("a").Where(link => link.QuerySelector(".sr-only") is not null).ToArray();
        marked.ShouldHaveSingleItem().GetAttribute("href").ShouldBe("/tournaments/abc/portal/scores");
        marked[0].QuerySelector(".sr-only")!.TextContent.ShouldBe("(placeholder)");
        cut.Find(".side-note").TextContent.ShouldBe("* Placeholder, not real yet");
    }

    [Fact(DisplayName = "There should be no placeholder note when every area shown is real")]
    public void Render_ShouldHaveNoNote_WhenNoAreaIsAPlaceholder()
    {
        // Arrange
        SignIn(Permissions.EditTournament);

        // Act
        var cut = Render();

        // Assert
        cut.FindAll(".side-note").ShouldBeEmpty();
    }

    [Theory(DisplayName = "Should be empty when there is nothing to open")]
    [InlineData("abc", false, TestDisplayName = "A person with no area")]
    [InlineData(null, true, TestDisplayName = "No tournament")]
    public void Render_ShouldBeEmpty_WhenNothingCanBeOpened(string? tournamentId, bool hasArea)
    {
        // Arrange
        SignIn(hasArea ? Permissions.EditTournament : Permissions.CreateArticle);

        // Act
        var cut = Render(tournamentId: tournamentId);

        // Assert
        cut.FindAll("a").ShouldBeEmpty();
        cut.FindAll("h2").ShouldBeEmpty();
    }
}