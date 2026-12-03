using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.ManagementPortalLock")]
public sealed class ManagementPortalLockTests
{
    private static readonly ManagementModuleCatalog Catalog = new(
        [ManagementModuleFactory.Create(route: "/management/addresses", permission: Permissions.GetUsers)]);

    private static readonly ManagementModuleCatalog DevelopmentCatalog =
        ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Development });

    private static IReadOnlyList<(Type Page, string Route)> PortalPages()
        => [.. typeof(ManagementHome).Assembly.GetTypes()
            .SelectMany(page => page.GetCustomAttributes<RouteAttribute>().Select(route => (Page: page, Route: route.Template)))
            .Where(entry => ManagementPortal.Contains(entry.Route))];

    private static List<AuthorizeAttribute> Lock(string route, ManagementModuleCatalog? catalog = null)
    {
        var endpoint = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse(route), order: 0);

        ManagementPortalConfiguration.Lock(endpoint, catalog ?? Catalog);

        return [.. endpoint.Metadata.OfType<AuthorizeAttribute>()];
    }

    [Theory(DisplayName = "A portal page should get the policy of the module that owns its address")]
    [InlineData("/management/addresses", TestDisplayName = "The module address")]
    [InlineData("/management/addresses/{Id}", TestDisplayName = "A page below the module")]
    [InlineData("/Management/Addresses", TestDisplayName = "Another letter case")]
    [InlineData("management/addresses", TestDisplayName = "No leading slash")]
    public void Lock_ShouldAddModulePolicy_WhenModuleOwnsPage(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(Permissions.GetUsers.PolicyName);
    }

    [Theory(DisplayName = "A portal page that no module owns should be refused to everyone")]
    [InlineData("/management/other", TestDisplayName = "An unknown portal address")]
    [InlineData("/management/addresses-export", TestDisplayName = "An address that only starts like a module")]
    [InlineData("/management/no-access/extra", TestDisplayName = "A page below no-access")]
    [InlineData("/management/bowlers", TestDisplayName = "A group's address")]
    public void Lock_ShouldRefuseAll_WhenNoModuleOwnsPage(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(ManagementPortal.RefuseAllPolicy);
    }

    [Fact(DisplayName = "Home should get the portal policy")]
    public void Lock_ShouldAddPortalPolicy_WhenPageIsHome()
    {
        // Arrange
        // Act
        var attributes = Lock(ManagementPortal.HomeRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBe(ManagementPortal.AccessPolicy);
    }

    [Fact(DisplayName = "The no-access page should ask for sign-in and nothing else")]
    public void Lock_ShouldAskForSignInOnly_WhenPageIsNoAccess()
    {
        // Arrange
        // Act
        var attributes = Lock(ManagementPortal.NoAccessRoute);

        // Assert
        attributes.ShouldHaveSingleItem().Policy.ShouldBeNull();
    }

    [Theory(DisplayName = "A page outside the portal should be left alone")]
    [InlineData("/", TestDisplayName = "The public home page")]
    [InlineData("/tournaments/{Id}", TestDisplayName = "A public page")]
    [InlineData("/management-team", TestDisplayName = "A public address that starts like the portal")]
    public void Lock_ShouldLeavePageAlone_WhenOutsidePortal(string route)
    {
        // Arrange
        // Act
        var attributes = Lock(route);

        // Assert
        attributes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The sample pages should be refused outside Development, where no module owns them")]
    public void Lock_ShouldRefuseSamplePages_WhenOutsideDevelopment()
    {
        // Arrange
        var catalog = ManagementModuleCatalog.For(new HostingEnvironment { EnvironmentName = Environments.Production });
        var routes = PortalPages().Select(entry => entry.Route).Where(route => route.Contains("/samples/", StringComparison.Ordinal)).ToList();

        // Act
        var policies = routes.SelectMany(route => Lock(route, catalog)).Select(attribute => attribute.Policy);

        // Assert
        routes.ShouldNotBeEmpty();
        policies.ShouldAllBe(policy => policy == ManagementPortal.RefuseAllPolicy);
    }

    [Fact(DisplayName = "Every portal page should declare the policy the lock would give it")]
    public void PortalPages_ShouldDeclareTheirPolicy_WhenUnderPortal()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages.Where(entry =>
        {
            var attribute = entry.Page.GetCustomAttribute<AuthorizeAttribute>();

            if (attribute is null)
            {
                return true;
            }

            var expected = entry.Route switch
            {
                ManagementPortal.HomeRoute => ManagementPortal.AccessPolicy,
                ManagementPortal.NoAccessRoute => null,
                _ => DevelopmentCatalog.FindOwner(entry.Route)?.Permission.PolicyName ?? "a registered module",
            };

            return attribute.Policy != expected;
        }).Select(entry => $"{entry.Page.Name} ({entry.Route})");

        // Assert
        pages.Count.ShouldBeGreaterThanOrEqualTo(2);
        wrong.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Every portal page should use the portal's layout")]
    public void PortalPages_ShouldUsePortalLayout_WhenUnderPortal()
    {
        // Arrange
        var pages = PortalPages();

        // Act
        var wrong = pages
            .Where(entry => entry.Page.GetCustomAttribute<LayoutAttribute>()?.LayoutType != typeof(ManagementLayout))
            .Select(entry => entry.Page.Name);

        // Assert
        wrong.ShouldBeEmpty();
    }
}