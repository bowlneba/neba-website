using System.Security.Claims;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementModuleCatalog")]
public sealed class ManagementModuleCatalogTests
{
    private static readonly ManagementModule People = ManagementModuleFactory.Create(
        name: "People", route: "/management/people", permission: Permissions.GetUsers);

    private static readonly ManagementModule Tax = ManagementModuleFactory.Create(
        name: "Tax", route: "/management/tax", permission: Permissions.ViewBackgroundJobsDashboard);

    private static readonly ManagementModuleCatalog Catalog = new([People, Tax]);

    private static ClaimsPrincipal User(params Permissions[] permissions)
        => new(new ClaimsIdentity(permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value)), "Test"));

    [Fact(DisplayName = "A person with no module permission should see no module")]
    public void VisibleTo_ShouldReturnNothing_WhenPersonHasNoModulePermission()
    {
        // Arrange
        var user = User(Permissions.CreateArticle, Permissions.EditTournament);

        // Act
        var modules = Catalog.VisibleTo(user);

        // Assert
        modules.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A person with one module's permission should see that module only")]
    public void VisibleTo_ShouldReturnOneModule_WhenPersonHasOnePermission()
    {
        // Arrange
        var user = User(Permissions.ViewBackgroundJobsDashboard);

        // Act
        var modules = Catalog.VisibleTo(user);

        // Assert
        modules.ShouldBe([Tax]);
    }

    [Fact(DisplayName = "A person with every module's permission should see every module")]
    public void VisibleTo_ShouldReturnEveryModule_WhenPersonHasEveryPermission()
    {
        // Arrange
        var user = User(Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Act
        var modules = Catalog.VisibleTo(user);

        // Assert
        modules.ShouldBe([People, Tax]);
    }

    [Theory(DisplayName = "A module should own its address and every address below it")]
    [InlineData("/management/tax", true, TestDisplayName = "Its own address")]
    [InlineData("/Management/Tax", true, TestDisplayName = "Another letter case")]
    [InlineData("/management/tax/{Id}", true, TestDisplayName = "An address below it")]
    [InlineData("/management/taxes", false, TestDisplayName = "An address that only starts with the same letters")]
    [InlineData("/management", false, TestDisplayName = "The address above it")]
    public void Owns_ShouldMatch_WhenAddressIsItsOwnOrBelow(string route, bool expected)
    {
        // Arrange
        // Act
        var owns = Tax.Owns(route);

        // Assert
        owns.ShouldBe(expected);
    }

    [Fact(DisplayName = "FindOwner should choose the longest match")]
    public void FindOwner_ShouldChooseLongestMatch_WhenSeveralModulesMatch()
    {
        // Arrange
        var filing = ManagementModuleFactory.Create(name: "Filing", route: "/management/tax/filing");
        var catalog = new ManagementModuleCatalog([Tax, filing]);

        // Act
        var owner = catalog.FindOwner("/management/tax/filing/{Year}");

        // Assert
        owner.ShouldBe(filing);
    }

    [Fact(DisplayName = "FindOwner should return null for an address no module owns")]
    public void FindOwner_ShouldReturnNull_WhenNoModuleOwnsAddress()
    {
        // Arrange
        // Act
        var owner = Catalog.FindOwner("/management/other");

        // Assert
        owner.ShouldBeNull();
    }

    [Theory(DisplayName = "The sample modules should exist in Development only")]
    [InlineData("Development", true, TestDisplayName = "Development")]
    [InlineData("Staging", false, TestDisplayName = "Staging")]
    [InlineData("Production", false, TestDisplayName = "Production")]
    [InlineData("Testing", false, TestDisplayName = "Testing")]
    public void For_ShouldIncludeSamples_WhenInDevelopmentOnly(string environmentName, bool expected)
    {
        // Arrange
        IHostEnvironment environment = new HostingEnvironment { EnvironmentName = environmentName };

        // Act
        var catalog = ManagementModuleCatalog.For(environment);

        // Assert
        catalog.Modules.Any(module => module.Route.Contains("/samples/", StringComparison.Ordinal)).ShouldBe(expected);
    }

    [Fact(DisplayName = "Every module should live under /management and have a name, a group and an icon of its own address")]
    public void Modules_ShouldBeComplete_WhenRegistered()
    {
        // Arrange
        var modules = ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Development }).Modules;

        // Act
        var incomplete = modules.Where(module =>
            !module.Route.StartsWith(ManagementPortal.HomeRoute + "/", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(module.Name)
            || string.IsNullOrWhiteSpace(module.Group)
            || string.IsNullOrWhiteSpace(module.Icon));

        // Assert
        incomplete.ShouldBeEmpty();
        modules.Select(module => module.Route).ShouldBeUnique();
    }
}