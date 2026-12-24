using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

[UnitTest]
[Component("Website.Tournaments.Portal.TournamentPortalPolicy")]
public sealed class TournamentPortalPolicyTests
{
    private static async Task<bool> AuthorizeAsync(string policy, ClaimsPrincipal user, TournamentAreaCatalog? catalog = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTournamentPortal(catalog);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        return result.Succeeded;
    }

    private static ClaimsPrincipal User(IEnumerable<Permissions> permissions, bool signedIn = true)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)),
            signedIn ? "Test" : null));

    [Fact(DisplayName = "A person with one area's permission should pass")]
    public async Task AccessPolicy_ShouldPass_WhenPersonHasOneArea()
    {
        // Arrange
        var user = User([Permissions.ManageTournamentStatus]);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A person who may only view registrations should pass")]
    public async Task AccessPolicy_ShouldPass_WhenPersonMayOnlyViewRegistrations()
    {
        // Arrange
        var user = User([Permissions.ViewRegistrations]);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A person with permissions that open no area should be refused")]
    public async Task AccessPolicy_ShouldRefuse_WhenPermissionsOpenNoArea()
    {
        // Arrange
        var user = User([Permissions.CreateArticle, Permissions.EditTournament]);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A person who is not signed in should be refused whatever claims they carry")]
    public async Task AccessPolicy_ShouldRefuse_WhenNotSignedIn()
    {
        // Arrange
        var user = User(Permissions.List, signedIn: false);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A person with only the delete permission should pass with no areas registered")]
    public async Task AccessPolicy_ShouldPass_WhenPersonCanDeleteAndThereAreNoAreas()
    {
        // Arrange
        var user = User([Permissions.DeleteTournament]);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user, new TournamentAreaCatalog([]));

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "With no areas the policy should refuse a person without an overview permission")]
    public async Task AccessPolicy_ShouldRefuse_WhenThereAreNoAreas()
    {
        // Arrange
        var user = User(Permissions.List.Except(TournamentPortal.OverviewPermissions));

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.AccessPolicy, user, new TournamentAreaCatalog([]));

        // Assert
        passed.ShouldBeFalse();
    }

    // ManagementPortalPolicyTests in Neba.Api.Tests searches the API for this exact text.
    [Fact(DisplayName = "The portal's policy should keep the name the API is searched for")]
    public void AccessPolicy_ShouldKeepItsName_WhenTheApiCheckReliesOnIt()
    {
        // Arrange
        // Act
        const string name = TournamentPortal.AccessPolicy;

        // Assert
        name.ShouldBe("CanAccessTournamentPortal");
    }

    [Fact(DisplayName = "The refuse-all policy should refuse a holder of every permission")]
    public async Task RefuseAllPolicy_ShouldRefuse_WhenPersonHasEveryPermission()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(TournamentPortal.RefuseAllPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }
}