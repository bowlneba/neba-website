using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Tournaments.ListTournamentsInSeason;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListTournamentsInSeason;

[UnitTest]
[Component("Tournaments")]
public sealed class ListTournamentsInSeasonQueryTests
{
    [Fact(DisplayName = "Expiry should be 14 days")]
    public void Expiry_ShouldBe14Days()
    {
        // Act
        var query = new ListTournamentsInSeasonQuery { SeasonId = SeasonId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Expiry.ShouldBe(TimeSpan.FromDays(14));
    }

    [Fact(DisplayName = "Cache key should follow neba:tournaments:{seasonId}:list:scope:{scope} format")]
    public void Cache_Key_ShouldFollowExpectedFormat()
    {
        // Arrange
        var seasonId = SeasonId.New();

        // Act
        var query = new ListTournamentsInSeasonQuery { SeasonId = seasonId, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Key.ShouldBe($"neba:tournaments:{seasonId}:list:scope:management-v2+lane-pattern");
    }

    [Fact(DisplayName = "Cache key should be specific to the season")]
    public void Cache_Key_ShouldBeSpecificToSeason()
    {
        // Act
        var query1 = new ListTournamentsInSeasonQuery { SeasonId = SeasonId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };
        var query2 = new ListTournamentsInSeasonQuery { SeasonId = SeasonId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query1.Cache.Key.ShouldNotBe(query2.Cache.Key);
    }

    [Fact(DisplayName = "Cache key should differ by caller scope")]
    public void Cache_Key_ShouldDifferByCallerScope()
    {
        // Arrange
        var seasonId = SeasonId.New();

        // Act
        var anonymous = new ListTournamentsInSeasonQuery { SeasonId = seasonId, CallerIsAuthenticated = false, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false };
        var authenticated = new ListTournamentsInSeasonQuery { SeasonId = seasonId, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = false, CallerMaySetLanePattern = false };
        var management = new ListTournamentsInSeasonQuery { SeasonId = seasonId, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = false };
        var managementWithLanePattern = new ListTournamentsInSeasonQuery { SeasonId = seasonId, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        anonymous.Cache.Key.ShouldBe($"neba:tournaments:{seasonId}:list:scope:public");
        authenticated.Cache.Key.ShouldBe($"neba:tournaments:{seasonId}:list:scope:authenticated");
        management.Cache.Key.ShouldBe($"neba:tournaments:{seasonId}:list:scope:management-v2");
        managementWithLanePattern.Cache.Key.ShouldBe($"neba:tournaments:{seasonId}:list:scope:management-v2+lane-pattern");
    }

    [Fact(DisplayName = "Cache tags should contain neba")]
    public void Cache_Tags_ShouldContainNebaTag()
    {
        // Act
        var query = new ListTournamentsInSeasonQuery { SeasonId = SeasonId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.ShouldContain("neba");
    }

    [Fact(DisplayName = "Cache tags should contain neba:tournaments")]
    public void Cache_Tags_ShouldContainTournamentsTag()
    {
        // Act
        var query = new ListTournamentsInSeasonQuery { SeasonId = SeasonId.New(), CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.ShouldContain("neba:tournaments");
    }

    [Fact(DisplayName = "Cache tags should contain season-specific tag")]
    public void Cache_Tags_ShouldContainSeasonSpecificTag()
    {
        // Arrange
        var seasonId = SeasonId.New();

        // Act
        var query = new ListTournamentsInSeasonQuery { SeasonId = seasonId, CallerIsAuthenticated = true, CallerHasTournamentManagementPermission = true, CallerMaySetLanePattern = true };

        // Assert
        query.Cache.Tags.ShouldContain($"neba:tournaments:{seasonId}");
    }

    [Fact(DisplayName = "Cache tags should contain the sponsors tag, so a sponsor edit clears the list")]
    public void Cache_Tags_ShouldContainSponsorsTag()
    {
        // Arrange

        // Act
        var query = new ListTournamentsInSeasonQuery
        {
            SeasonId = SeasonId.New(),
            CallerIsAuthenticated = false,
            CallerHasTournamentManagementPermission = false,
            CallerMaySetLanePattern = false
        };

        // Assert
        query.Cache.Tags.ShouldContain("neba:sponsors");
    }
}