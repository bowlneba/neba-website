using System.Security.Claims;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentAreaCatalog")]
public sealed class TournamentAreaCatalogTests
{
    private static readonly TournamentArea Pattern = TournamentAreaFactory.Create(
        name: "Pattern", path: "lane-pattern", permission: Permissions.EditTournament);

    private static readonly TournamentArea Lanes = TournamentAreaFactory.Create(
        name: "Lanes", path: "lanes", isPerSquad: true, permission: Permissions.ManageTournamentStatus);

    private static readonly TournamentArea Scores = TournamentAreaFactory.Create(
        name: "Scores", path: "scores", isPerSquad: true, permission: Permissions.CreateArticle);

    private static readonly TournamentAreaCatalog Catalog = new([Pattern, Lanes, Scores]);

    private static ClaimsPrincipal User(params Permissions[] permissions)
        => new(new ClaimsIdentity(permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test"));

    [Fact(DisplayName = "A person should see the areas their permissions open, in catalog order")]
    public void VisibleTo_ShouldReturnOpenAreas_WhenPersonHasSomePermissions()
    {
        // Arrange
        var user = User(Permissions.CreateArticle, Permissions.EditTournament);

        // Act
        var visible = Catalog.VisibleTo(user);

        // Assert
        visible.ShouldBe([Pattern, Scores]);
        Catalog.CanOpenOverview(user).ShouldBeTrue();
    }

    [Fact(DisplayName = "A person whose permissions open no area should see none")]
    public void VisibleTo_ShouldReturnNothing_WhenPermissionsOpenNoArea()
    {
        // Arrange
        var user = User(Permissions.GetUsers);

        // Act
        var visible = Catalog.VisibleTo(user);

        // Assert
        visible.ShouldBeEmpty();
        Catalog.CanOpenOverview(user).ShouldBeFalse();
    }

    [Theory(DisplayName = "An area hidden for teams should be left out of a team tournament only")]
    [InlineData(true, 0, TestDisplayName = "Team")]
    [InlineData(false, 1, TestDisplayName = "Singles")]
    public void VisibleTo_ShouldFollowTheTeamRule(bool isTeamEvent, int expected)
    {
        // Arrange
        var catalog = new TournamentAreaCatalog(
            [TournamentAreaFactory.Create(permission: Permissions.EditTournament, hiddenForTeams: true)]);

        // Act
        var visible = catalog.VisibleTo(User(Permissions.EditTournament), isTeamEvent);

        // Assert
        visible.Count.ShouldBe(expected);
    }

    [Theory(DisplayName = "A permission for one of the overview's own actions should open it with no area")]
    [InlineData("Tournaments.ManageTournamentStatus", TestDisplayName = "Truncating and cancelling")]
    [InlineData("Tournaments.DeleteTournament", TestDisplayName = "Deleting")]
    public void CanOpenOverview_ShouldPass_WhenPersonHasOnlyOverviewPermission(string permission)
    {
        // Arrange
        var catalog = new TournamentAreaCatalog([]);
        var user = User(Permissions.FromValue(permission));

        // Act
        var canOpen = catalog.CanOpenOverview(user);

        // Assert
        canOpen.ShouldBeTrue();
    }

    [Theory(DisplayName = "An address should belong to the area that owns it")]
    [InlineData("lane-pattern", "Pattern", TestDisplayName = "An area's address")]
    [InlineData("Lane-Pattern/edit", "Pattern", TestDisplayName = "A page below it, in another letter case")]
    [InlineData("lanes", "Lanes", TestDisplayName = "A squad area with no squad yet")]
    [InlineData("squads/7/lanes", "Lanes", TestDisplayName = "One squad's lanes")]
    [InlineData("squads/{SquadId}/scores/edit", "Scores", TestDisplayName = "The same squad's scores, which another permission opens")]
    [InlineData("lane-pattern-export", null, TestDisplayName = "An address that only starts like an area")]
    [InlineData("squads/7", null, TestDisplayName = "A squad with no area")]
    [InlineData("squads/7/lane-pattern", null, TestDisplayName = "An area that is not about a squad")]
    [InlineData("squads/7/squads/7/lanes", null, TestDisplayName = "A squad inside a squad")]
    [InlineData("", null, TestDisplayName = "The overview")]
    public void FindOwner_ShouldReturnOwningArea_WhenGivenAreaPath(string areaPath, string? expected)
    {
        // Arrange
        // Act
        var owner = Catalog.FindOwner(areaPath);

        // Assert
        owner?.Name.ShouldBe(expected);
        (owner is null).ShouldBe(expected is null);
    }

    [Fact(DisplayName = "The longest match should win when one area's address is below another's")]
    public void FindOwner_ShouldReturnLongestMatch_WhenAreasNest()
    {
        // Arrange
        var fines = TournamentAreaFactory.Create(name: "Fines", path: "fines");
        var unpaid = TournamentAreaFactory.Create(name: "Unpaid", path: "fines/unpaid");
        var catalog = new TournamentAreaCatalog([fines, unpaid]);

        // Act
        var owner = catalog.FindOwner("fines/unpaid/7");

        // Assert
        owner.ShouldBe(unpaid);
    }

    [Fact(DisplayName = "Only an area about a squad should put the squad in its address")]
    public void Href_ShouldHoldSquad_WhenAreaIsPerSquad()
    {
        // Arrange
        // Act
        // Assert
        Lanes.Href("abc", "7").ShouldBe("/tournaments/abc/portal/squads/7/lanes");
        Lanes.Href("abc").ShouldBe("/tournaments/abc/portal/lanes");
        Pattern.Href("abc", "7").ShouldBe("/tournaments/abc/portal/lane-pattern");
    }

    [Theory(DisplayName = "Scores should show to its permission holder, and not for a team tournament")]
    [InlineData(false, true, TestDisplayName = "Singles")]
    [InlineData(true, false, TestDisplayName = "Team")]
    public void Create_ShouldShowScoresByPermissionAndType(bool isTeamEvent, bool expected)
    {
        // Arrange
        var catalog = TournamentAreaCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.ViewScores), isTeamEvent);

        // Assert
        visible.Contains(TournamentAreas.Scores).ShouldBe(expected);
        TournamentAreas.ScoresPolicy.ShouldBe(Permissions.ViewScores.PolicyName);
    }

    [Theory(DisplayName = "Prize List should show to its permission holder, team events included, just before Reports")]
    [InlineData(false, TestDisplayName = "Singles")]
    [InlineData(true, TestDisplayName = "Team")]
    public void Create_ShouldShowPrizeListByPermission(bool isTeamEvent)
    {
        // Arrange
        var catalog = TournamentAreaCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.ManagePrizeList), isTeamEvent);
        var all = catalog.VisibleTo(User([.. Permissions.List])).ToList();

        // Assert
        visible.ShouldContain(TournamentAreas.PrizeList);
        all.IndexOf(TournamentAreas.PrizeList).ShouldBe(all.IndexOf(TournamentAreas.Reports) - 1);
        TournamentAreas.PrizeListPolicy.ShouldBe(Permissions.ManagePrizeList.PolicyName);
    }

    [Theory(DisplayName = "Lineage should show to its permission holder, team events included, before Side Prize Funds and Prize List")]
    [InlineData(false, TestDisplayName = "Singles")]
    [InlineData(true, TestDisplayName = "Team")]
    public void Create_ShouldShowLineageByPermission(bool isTeamEvent)
    {
        // Arrange
        var catalog = TournamentAreaCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.ManageLineage), isTeamEvent);
        var all = catalog.VisibleTo(User([.. Permissions.List])).ToList();

        // Assert
        visible.ShouldContain(TournamentAreas.Lineage);
        TournamentAreas.Lineage.Group.ShouldBe(TournamentAreaGroups.Money);
        all.IndexOf(TournamentAreas.Lineage).ShouldBe(all.IndexOf(TournamentAreas.Fines) + 1);
        all.IndexOf(TournamentAreas.SidePrizeFunds).ShouldBe(all.IndexOf(TournamentAreas.Lineage) + 1);
        all.IndexOf(TournamentAreas.PrizeList).ShouldBe(all.IndexOf(TournamentAreas.SidePrizeFunds) + 1);
        TournamentAreas.LineagePolicy.ShouldBe(Permissions.ManageLineage.PolicyName);
    }

    [Theory(DisplayName = "Side Prize Funds should show to its permission holder, and not for a team tournament")]
    [InlineData(false, true, TestDisplayName = "Singles")]
    [InlineData(true, false, TestDisplayName = "Team")]
    public void Create_ShouldShowSidePrizeFundsByPermissionAndType(bool isTeamEvent, bool expected)
    {
        // Arrange
        var catalog = TournamentAreaCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.ManageSideFunds), isTeamEvent);
        var others = catalog.VisibleTo(User(Permissions.ManageLineage), isTeamEvent);

        // Assert
        visible.Contains(TournamentAreas.SidePrizeFunds).ShouldBe(expected);
        others.ShouldNotContain(TournamentAreas.SidePrizeFunds);
        TournamentAreas.SidePrizeFundsPolicy.ShouldBe(Permissions.ManageSideFunds.PolicyName);
    }

    [Theory(DisplayName = "Reports should come last, show to its permission holder, and not for a team tournament")]
    [InlineData(false, true, TestDisplayName = "Singles")]
    [InlineData(true, false, TestDisplayName = "Team")]
    public void Create_ShouldShowReportsByPermissionAndType(bool isTeamEvent, bool expected)
    {
        // Arrange
        var catalog = TournamentAreaCatalog.Create();

        // Act
        var visible = catalog.VisibleTo(User(Permissions.PrintFinalsReports), isTeamEvent);

        // Assert
        visible.Contains(TournamentAreas.Reports).ShouldBe(expected);
        catalog.VisibleTo(User([.. Permissions.List])).Last().ShouldBe(TournamentAreas.Reports);
        TournamentAreas.ReportsPolicy.ShouldBe(Permissions.PrintFinalsReports.PolicyName);
    }

    [Fact(DisplayName = "The registered areas should each have their own address")]
    public void Create_ShouldRegisterAreasWithOwnAddresses_WhenCalled()
    {
        // Arrange
        var user = User([.. Permissions.List]);

        // Act
        var areas = TournamentAreaCatalog.Create().VisibleTo(user);

        // Assert
        areas.ShouldNotBeEmpty();
        areas.Select(area => area.Path).ShouldBeUnique();
    }
}