using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortal")]
public sealed class TournamentPortalTests
{
    [Theory(DisplayName = "Only a tournament's portal and the no-access page should be portal addresses")]
    [InlineData("/tournaments/abc/portal", true, TestDisplayName = "The overview")]
    [InlineData("/tournaments/abc/portal/", true, TestDisplayName = "A trailing slash")]
    [InlineData("/Tournaments/abc/Portal/Fines", true, TestDisplayName = "Another letter case")]
    [InlineData("/tournaments/{Id}/portal/squads/{SquadId}/lanes", true, TestDisplayName = "A page's route")]
    [InlineData("/tournament-portal/no-access", true, TestDisplayName = "The no-access page")]
    [InlineData("/tournaments/abc", false, TestDisplayName = "The public page")]
    [InlineData("/tournaments/abc/edit", false, TestDisplayName = "The edit page")]
    [InlineData("/tournaments/abc/portal-x", false, TestDisplayName = "An address that only starts like the portal")]
    [InlineData("/tournaments/portal", false, TestDisplayName = "A tournament called portal")]
    [InlineData("/tournaments//portal", false, TestDisplayName = "No tournament")]
    [InlineData("/series/abc/portal", false, TestDisplayName = "Another resource")]
    [InlineData("/", false, TestDisplayName = "The public home page")]
    public void Contains_ShouldMatchPortalAddressesOnly_WhenGivenPath(string path, bool expected)
    {
        // Arrange
        // Act
        var contains = TournamentPortal.Contains(path);

        // Assert
        contains.ShouldBe(expected);
    }

    [Theory(DisplayName = "A portal address should split into the tournament and the area path")]
    [InlineData("/tournaments/abc/portal", "", TestDisplayName = "The overview")]
    [InlineData("/tournaments/abc/portal/fines/", "fines", TestDisplayName = "An area with a trailing slash")]
    [InlineData("/tournaments/abc/portal/squads/7/lanes", "squads/7/lanes", TestDisplayName = "A squad's page")]
    public void TryRead_ShouldSplitAddress_WhenInPortal(string path, string expectedAreaPath)
    {
        // Arrange
        // Act
        var read = TournamentPortal.TryRead(path, out var tournamentId, out var areaPath);

        // Assert
        read.ShouldBeTrue();
        tournamentId.ShouldBe("abc");
        areaPath.ShouldBe(expectedAreaPath);
    }

    [Theory(DisplayName = "The squad should come from an area path that has one")]
    [InlineData("squads/7/lanes", "7", TestDisplayName = "A squad's page")]
    [InlineData("Squads/7/lanes/edit", "7", TestDisplayName = "A page below it, in another letter case")]
    [InlineData("squads/7", null, TestDisplayName = "A squad with no area")]
    [InlineData("squads//lanes", null, TestDisplayName = "An empty squad")]
    [InlineData("lanes", null, TestDisplayName = "An area with no squad")]
    [InlineData("", null, TestDisplayName = "The overview")]
    public void SquadIn_ShouldReadSquad_WhenPathHasOne(string areaPath, string? expected)
    {
        // Arrange
        // Act
        var squadId = TournamentPortal.SquadIn(areaPath);

        // Assert
        squadId.ShouldBe(expected);
    }
}