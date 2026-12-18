using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Cache;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.ManagementSidebar")]
public sealed class ManagementSidebarTests : IDisposable
{
    private static readonly ManagementModule Addresses = ManagementModuleFactory.Create(
        name: "Addresses", group: "People", route: "/management/addresses", permission: Permissions.GetUsers);

    private static readonly ManagementModule Filing = ManagementModuleFactory.Create(
        name: "Filing", group: "Tax", route: "/management/filing", permission: Permissions.ViewBackgroundJobsDashboard);

    private static readonly ManagementModule Pay = ManagementModuleFactory.Create(
        name: "Pay", group: "Tax", route: "/management/pay", permission: Permissions.ViewBackgroundJobsDashboard);

    private static readonly ManagementModule Centers = ManagementModuleFactory.CreateWithoutGroup(
        name: "Centers", route: "/management/centers", permission: Permissions.ViewBowlingCenters);

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;
    private readonly ToastService _toastService = new();

    public ManagementSidebarTests()
    {
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([Addresses, Filing, Pay, Centers]));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    // Replaces the made-up catalog, and registers what the tools need.
    private void UseRealCatalog()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddSingleton(ManagementModuleCatalog.Create());
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.bowlneba.com") });
        _ctx.Services.AddSingleton(new Mock<ICacheApi>(MockBehavior.Strict).Object);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), NullLogger<ApiExecutor>.Instance));

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessor.Object);

        var environment = new Mock<IWebHostEnvironment>(MockBehavior.Strict);
        environment.Setup(host => host.EnvironmentName).Returns("Production");
        _ctx.Services.AddSingleton(environment.Object);
    }

    private IRenderedComponent<ManagementSidebar> Render(params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);
        _auth.SetPolicies([.. permissions.Select(permission => permission.PolicyName)]);

        return _ctx.Render<ManagementSidebar>();
    }

    [Fact(DisplayName = "Should show Home, and the modules the person may open under their groups")]
    public void Render_ShouldShowModulesByGroup_WhenPersonHasModules()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["People", "Tax"]);
        cut.FindAll("a").Select(link => link.GetAttribute("href"))
            .ShouldBe(["management", "management/addresses", "management/filing", "management/pay"]);
    }

    [Fact(DisplayName = "Should leave out a group with no module the person may open")]
    public void Render_ShouldLeaveOutGroup_WhenPersonHasNoneOfItsModules()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.GetUsers);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["People"]);
        cut.Markup.ShouldNotContain("Filing");
    }

    [Fact(DisplayName = "Should show no link, Home included, to someone with no module")]
    public void Render_ShouldShowNoLink_WhenPersonHasNoModule()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.CreateArticle);

        // Assert
        cut.FindAll("a").ShouldBeEmpty();
        cut.Markup.ShouldContain("Management");
    }

    [Fact(DisplayName = "A module with no group should have a dividing line and no heading")]
    public void Render_ShouldDrawLine_WhenModuleHasNoGroup()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.ViewBowlingCenters);

        // Assert
        cut.FindAll("h2").ShouldBeEmpty();
        cut.Find("hr + a").GetAttribute("href").ShouldBe("management/centers");
        cut.FindAll("a").Select(link => link.GetAttribute("href")).ShouldBe(["management", "management/centers"]);
    }

    [Fact(DisplayName = "Grouped then ungrouped modules should give one heading and one line, in catalog order")]
    public void Render_ShouldKeepCatalogOrder_WhenGroupedAndUngrouped()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.GetUsers, Permissions.ViewBowlingCenters);

        // Assert
        cut.FindAll("h2").Count.ShouldBe(1);
        cut.FindAll("hr").Count.ShouldBe(1);
        cut.FindAll("a").Select(link => link.GetAttribute("href"))
            .ShouldBe(["management", "management/addresses", "management/centers"]);
    }

    [Fact(DisplayName = "A module with no group that the person may not open should leave no line")]
    public void Render_ShouldDrawNoLine_WhenUngroupedModuleIsHidden()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.GetUsers);

        // Assert
        cut.FindAll("hr").ShouldBeEmpty();
    }

    [Fact(DisplayName = "System should come last, with its modules and then its tools")]
    public void Render_ShouldDrawSystemLast_WhenPersonHasModulesAndTools()
    {
        // Arrange
        UseRealCatalog();

        // Act
        var cut = Render(Permissions.GetUsers, Permissions.ViewBowlerAddresses, Permissions.ViewBowlingCenters, Permissions.ClearCache);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Bowlers", "System"]);
        var entries = cut.FindAll(".side-link");
        entries.Select(entry => entry.GetAttribute("href")).ShouldBe(
            ["management", "management/bowlers/addresses", "management/bowling-centers", "management/users", null]);
        entries[^1].TextContent.ShouldContain("Clear Cache");
    }

    [Fact(DisplayName = "Someone with a tool and no module should still get Home and the System heading")]
    public void Render_ShouldShowSystem_WhenPersonHasOnlyATool()
    {
        // Arrange
        UseRealCatalog();

        // Act
        var cut = Render(Permissions.ClearCache);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["System"]);
        cut.FindAll("a").Select(link => link.GetAttribute("href")).ShouldBe(["management"]);
        cut.FindAll("button.side-link").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Someone with neither a System module nor a tool should see no System heading")]
    public void Render_ShouldLeaveOutSystem_WhenPersonHasNothingInIt()
    {
        // Arrange
        UseRealCatalog();

        // Act
        var cut = Render(Permissions.ViewBowlingCenters);

        // Assert
        cut.Markup.ShouldNotContain("System");
    }

    [Fact(DisplayName = "Someone who may view tax readiness should see Tax Reporting with Earnings, Pay and 1099 Filing, before System")]
    public void Render_ShouldShowTaxReporting_WhenPersonMayViewTaxReadiness()
    {
        // Arrange
        UseRealCatalog();

        // Act
        var cut = Render(Permissions.ViewTaxReadiness, Permissions.GetUsers);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Tax Reporting", "System"]);
        cut.FindAll("a").Select(link => link.GetAttribute("href"))
            .ShouldBe(["management", "management/tax/earnings", "management/tax/pay", "management/tax/filing", "management/users"]);
        cut.Find("a[href='management/tax/earnings']").TextContent.ShouldContain("Earnings");
    }

    [Theory(DisplayName = "Should mark the current page, and Home only on Home itself")]
    [InlineData("management", "management", TestDisplayName = "Home")]
    [InlineData("management/filing", "management/filing", TestDisplayName = "A module")]
    [InlineData("management/filing/2026", "management/filing", TestDisplayName = "A page below a module")]
    public void Render_ShouldMarkCurrentPage_WhenAddressMatches(string address, string expected)
    {
        // Arrange
        _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        // Act
        var cut = Render(Permissions.GetUsers, Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.FindAll("a[aria-current=page]").ShouldHaveSingleItem().GetAttribute("href").ShouldBe(expected);
    }
}