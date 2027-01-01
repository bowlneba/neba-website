using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.GetTournament;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.GetTournament;

[UnitTest]
[Component("Tournaments")]
public sealed class GetTournamentDetailQueryTests
{
    [Fact(DisplayName = "Expiry should be 5 days")]
    public void Expiry_ShouldBe5Days()
    {
        // Act
        var query = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Expiry.ShouldBe(TimeSpan.FromDays(5));
    }

    [Fact(DisplayName = "Cache key should follow neba:tournaments:{id}:scope:{scope} format")]
    public void Cache_Key_ShouldFollowExpectedFormat()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var query = new GetTournamentQuery { Id = id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Key.ShouldBe($"neba:tournaments:{id}:scope:management-v2+lane-pattern");
    }

    [Fact(DisplayName = "Cache key should be specific to the tournament")]
    public void Cache_Key_ShouldBeSpecificToTournament()
    {
        // Act
        var query1 = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };
        var query2 = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query1.Cache.Key.ShouldNotBe(query2.Cache.Key);
    }

    [Fact(DisplayName = "Cache key should differ by caller scope")]
    public void Cache_Key_ShouldDifferByCallerScope()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var anonymous = new GetTournamentQuery { Id = id, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false };
        var authenticated = new GetTournamentQuery { Id = id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false };
        var management = new GetTournamentQuery { Id = id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = false };
        var managementWithLanePattern = new GetTournamentQuery { Id = id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        anonymous.Cache.Key.ShouldBe($"neba:tournaments:{id}:scope:public");
        authenticated.Cache.Key.ShouldBe($"neba:tournaments:{id}:scope:authenticated");
        management.Cache.Key.ShouldBe($"neba:tournaments:{id}:scope:management-v2");
        managementWithLanePattern.Cache.Key.ShouldBe($"neba:tournaments:{id}:scope:management-v2+lane-pattern");
    }

    [Fact(DisplayName = "Cache tags should contain neba")]
    public void Cache_Tags_ShouldContainNebaTag()
    {
        // Act
        var query = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.ShouldContain("neba");
    }

    [Fact(DisplayName = "Cache tags should contain neba:tournaments")]
    public void Cache_Tags_ShouldContainTournamentsTag()
    {
        // Act
        var query = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.ShouldContain("neba:tournaments");
    }

    [Fact(DisplayName = "Cache tags should contain tournament-specific tag")]
    public void Cache_Tags_ShouldContainTournamentSpecificTag()
    {
        // Arrange
        var id = TournamentId.New();

        // Act
        var query = new GetTournamentQuery { Id = id, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.ShouldContain($"neba:tournaments:{id}");
    }

    [Fact(DisplayName = "Cache tags should contain exactly 6 tags")]
    public void Cache_Tags_ShouldContainExactly6Tags()
    {
        // Arrange

        // Act
        var query = new GetTournamentQuery { Id = TournamentId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.Count.ShouldBe(6);
        query.Cache.Tags.ShouldContain("neba:bowlers");
        query.Cache.Tags.ShouldContain("neba:sponsors");
    }
}