using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementPortalPolicy")]
public sealed class ManagementPortalPolicyTests
{
    private static async Task<bool> AuthorizeAsync(string policy, ClaimsPrincipal user, string environmentName, ManagementModuleCatalog? catalog = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddManagementPortal(new HostingEnvironment { EnvironmentName = environmentName }, catalog);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        return result.Succeeded;
    }

    private static ClaimsPrincipal User(IEnumerable<Permissions> permissions, bool signedIn = true)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)),
            signedIn ? "Test" : null));

    [Fact(DisplayName = "The portal should register the Addresses source for Home, one per request")]
    public void AddManagementPortal_ShouldRegisterAddressSource_WhenCalled()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddManagementPortal(new HostingEnvironment { EnvironmentName = Environments.Production });

        // Assert
        var source = services.Where(service => service.ServiceType == typeof(IWaitingWorkSource)).ShouldHaveSingleItem();
        source.ImplementationType.ShouldBe(typeof(Neba.Website.Server.Management.Bowlers.Addresses.BowlerAddressWaitingWork));
        source.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact(DisplayName = "A person with one module's permission should pass")]
    public async Task AccessPolicy_ShouldPass_WhenPersonHasOneModule()
    {
        // Arrange
        var user = User([Permissions.GetUsers]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A person with permissions that open no module should be refused")]
    public async Task AccessPolicy_ShouldRefuse_WhenPermissionsOpenNoModule()
    {
        // Arrange
        var user = User([Permissions.CreateArticle, Permissions.EditTournament]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A person who is not signed in should be refused whatever claims they carry")]
    public async Task AccessPolicy_ShouldRefuse_WhenNotSignedIn()
    {
        // Arrange
        var user = User(Permissions.List, signedIn: false);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "With no modules the policy should refuse everyone, even a holder of every permission")]
    public async Task AccessPolicy_ShouldRefuse_WhenThereAreNoModules()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(
            ManagementPortal.AccessPolicy, user, Environments.Production, new ManagementModuleCatalog([]));

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "The refuse-all policy should refuse a holder of every permission")]
    public async Task RefuseAllPolicy_ShouldRefuse_WhenPersonHasEveryPermission()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.RefuseAllPolicy, user, Environments.Development);

        // Assert
        passed.ShouldBeFalse();
    }
}