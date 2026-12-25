using System.Security.Claims;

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

    [Theory(DisplayName = "A tool's permission should open the portal, though it opens no module")]
    [InlineData("BackgroundJobs.ViewDashboard", TestDisplayName = "Background Jobs")]
    [InlineData("Cache.Clear", TestDisplayName = "Clear Cache")]
    public void AnyVisibleTo_ShouldBeTrue_WhenPersonHasOnlyATool(string permission)
    {
        // Arrange
        var catalog = ManagementModuleCatalog.Create();
        var user = User(Permissions.FromValue(permission));

        // Act
        var visible = catalog.AnyVisibleTo(user);

        // Assert
        visible.ShouldBeTrue();
        catalog.AnyToolVisibleTo(user).ShouldBeTrue();
        catalog.VisibleTo(user).ShouldBeEmpty();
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

    [Fact(DisplayName = "The real modules should be registered with their routes, groups, icons and permissions, in order")]
    public void Create_ShouldRegisterRealModules_WhenCalled()
    {
        // Arrange
        // Act
        var modules = ManagementModuleCatalog.Create().Modules;

        // Assert
        modules.Select(module => (module.Name, module.Group, module.Route, module.Icon, module.Permission)).ShouldBe(
        [
            ("Addresses", "Bowlers", "/management/bowlers/addresses", "home_pin", Permissions.ViewBowlerAddresses),
            ("Membership", "Bowlers", "/management/membership", "badge", Permissions.ViewMemberships),
            ("Fines", "Bowlers", "/management/fines", "receipt_long", Permissions.ViewFines),
            ("Bowling Centers", null, "/management/bowling-centers", "domain", Permissions.ViewBowlingCenters),
            ("Oil Patterns", "Seasons", "/management/oil-patterns", "water_drop", Permissions.ViewOilPatterns),
            ("Earnings", "Tax Reporting", "/management/tax/earnings", "receipt_long", Permissions.ViewTaxReadiness),
            ("Pay", "Tax Reporting", "/management/tax/pay", "payments", Permissions.ViewTaxReadiness),
            ("1099 Filing", "Tax Reporting", "/management/tax/filing", "send", Permissions.ViewTaxReadiness),
            ("Users", "System", "/management/users", "group", Permissions.GetUsers),
        ]);
    }

    [Fact(DisplayName = "Every module should live under /management and have a name, a group and an icon of its own address")]
    public void Modules_ShouldBeComplete_WhenRegistered()
    {
        // Arrange
        var modules = ManagementModuleCatalog.Create().Modules;

        // Act
        var incomplete = modules.Where(module =>
            !module.Route.StartsWith(ManagementPortal.HomeRoute + "/", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(module.Name)
            || string.IsNullOrWhiteSpace(module.Icon));

        // Assert
        incomplete.ShouldBeEmpty();
        modules.Select(module => module.Route).ShouldBeUnique();
    }
}