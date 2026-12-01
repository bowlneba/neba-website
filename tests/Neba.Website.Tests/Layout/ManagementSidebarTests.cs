using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;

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

    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public ManagementSidebarTests()
    {
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([Addresses, Filing, Pay]));
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<ManagementSidebar> Render(params Permissions[] permissions)
    {
        _auth.SetAuthorized("staff@example.com");
        _auth.SetClaims([.. permissions.Select(permission => new Claim(Permissions.ClaimType, permission.Value))]);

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