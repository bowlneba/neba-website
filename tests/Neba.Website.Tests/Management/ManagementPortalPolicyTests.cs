using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementPortalPolicy")]
public sealed class ManagementPortalPolicyTests
{
    private static async Task<bool> AuthorizeAsync(string policy, ClaimsPrincipal user, ManagementModuleCatalog? catalog = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddManagementPortal(catalog);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy);

        return result.Succeeded;
    }

    private static ClaimsPrincipal User(IEnumerable<Permissions> permissions, bool signedIn = true)
        => new(new ClaimsIdentity(
            permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)),
            signedIn ? "Test" : null));

    [Fact(DisplayName = "A person with only Tax.EnterPay should be refused: entering pay opens no module")]
    public async Task AccessPolicy_ShouldRefuse_WhenOnlyEnterTaxPay()
    {
        // Arrange
        var user = User([Permissions.EnterTaxPay]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "The portal should register each Home waiting work source, one per request")]
    public void AddManagementPortal_ShouldRegisterWaitingWorkSources_WhenCalled()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddManagementPortal();

        // Assert
        var sources = services.Where(service => service.ServiceType == typeof(IWaitingWorkSource)).ToList();
        sources.Select(source => source.ImplementationType).ShouldBe(
        [
            typeof(Neba.Website.Server.Management.Bowlers.Addresses.BowlerAddressWaitingWork),
            typeof(Neba.Website.Server.Management.Bowlers.Fines.FinesWaitingWork),
            typeof(Neba.Website.Server.Management.TaxReporting.Earnings.TaxEarningsWaitingWork),
            typeof(Neba.Website.Server.Management.TaxReporting.Filing.TaxFilingWaitingWork),
            typeof(Neba.Website.Server.Management.Users.UserWaitingWork),
        ]);
        sources.ShouldAllBe(source => source.Lifetime == ServiceLifetime.Scoped);
    }

    [Theory(DisplayName = "A person with one module's or tool's permission should pass")]
    [InlineData("Bowlers.ViewAddresses", TestDisplayName = "Addresses")]
    [InlineData("Memberships.View", TestDisplayName = "Membership")]
    [InlineData("Fines.View", TestDisplayName = "Fines")]
    [InlineData("BowlingCenters.ViewCenters", TestDisplayName = "Bowling Centers")]
    [InlineData("Tax.ViewReadiness", TestDisplayName = "Earnings")]
    [InlineData("System.GetUsers", TestDisplayName = "Users")]
    [InlineData("BackgroundJobs.ViewDashboard", TestDisplayName = "Background Jobs")]
    [InlineData("Cache.Clear", TestDisplayName = "Clear Cache")]
    public async Task AccessPolicy_ShouldPass_WhenPersonHasOneModuleOrTool(string permission)
    {
        // Arrange
        var user = User([Permissions.FromValue(permission)]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeTrue();
    }

    [Fact(DisplayName = "A person with permissions that open no module should be refused")]
    public async Task AccessPolicy_ShouldRefuse_WhenPermissionsOpenNoModule()
    {
        // Arrange
        var user = User([Permissions.CreateArticle, Permissions.EditTournament]);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "A person who is not signed in should be refused whatever claims they carry")]
    public async Task AccessPolicy_ShouldRefuse_WhenNotSignedIn()
    {
        // Arrange
        var user = User(Permissions.List, signedIn: false);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.AccessPolicy, user);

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
            ManagementPortal.AccessPolicy, user, new ManagementModuleCatalog([]));

        // Assert
        passed.ShouldBeFalse();
    }

    [Fact(DisplayName = "The refuse-all policy should refuse a holder of every permission")]
    public async Task RefuseAllPolicy_ShouldRefuse_WhenPersonHasEveryPermission()
    {
        // Arrange
        var user = User(Permissions.List);

        // Act
        var passed = await AuthorizeAsync(ManagementPortal.RefuseAllPolicy, user);

        // Assert
        passed.ShouldBeFalse();
    }
}