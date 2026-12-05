using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.AccountMenu")]
public sealed class AccountMenuTests : IDisposable
{
    private readonly BunitContext _ctx;
    private readonly BunitAuthorizationContext _authContext;
    private readonly ToastService _toastService;

    public AccountMenuTests()
    {
        _ctx = new BunitContext();
        _authContext = _ctx.AddAuthorization();
        _ctx.Services.AddScoped<SessionTokenCache>();

        _toastService = new ToastService();
        _ctx.Services.AddSingleton(_toastService);

        var httpContextAccessorMock = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessorMock.SetupGet(m => m.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessorMock.Object);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    [Fact(DisplayName = "Should render nothing when user is not authorized")]
    public void Render_ShouldRenderNothing_WhenUserIsNotAuthorized()
    {
        // Arrange
        _authContext.SetNotAuthorized();

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.FindAll("div.account-menu").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show Change Password to any signed-in user")]
    public void Render_ShouldShowChangePassword_WhenAuthorized()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.Find("a[href='/account/change-password']").TextContent.ShouldBe("Change Password");
    }

    [Fact(DisplayName = "Should not show Change Password to an anonymous visitor")]
    public void Render_ShouldNotShowChangePassword_WhenNotAuthorized()
    {
        // Arrange
        _authContext.SetNotAuthorized();

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.FindAll("a[href='/account/change-password']").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should render account trigger when user is authorized")]
    public void Render_ShouldRenderAccountTrigger_WhenUserIsAuthorized()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.Find("div.account-menu").ShouldNotBeNull();
        cut.Find("button.account-trigger").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should not use ARIA menu roles that promise keyboard menu behavior it doesn't implement")]
    public void Render_ShouldNotUseAriaMenuRoles()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies();

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.FindAll("[role='menu']").ShouldBeEmpty();
        cut.FindAll("[role='menuitem']").ShouldBeEmpty();
        cut.Find("button.account-trigger").GetAttribute("aria-label").ShouldBe("Account menu");
    }

    [Fact(DisplayName = "Should display the user's email and a logout link when authorized")]
    public void Render_ShouldDisplayEmailAndLogoutLink_WhenUserIsAuthorized()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetClaims(new Claim(ClaimTypes.Email, "bowler@bowlneba.com"));
        _authContext.SetPolicies();

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.Find("span.account-email").TextContent.ShouldBe("bowler@bowlneba.com");
        var links = cut.FindAll("a.account-dropdown-link");
        links[^1].GetAttribute("href").ShouldBe("/account/logout");
    }

    [Fact(DisplayName = "Should leave the staff tools to the Management Portal, even for someone who may use them all")]
    public void Render_ShouldShowNoStaffTools_WhenUserHoldsEveryPolicy()
    {
        // Arrange
        _authContext.SetAuthorized("test-user");
        _authContext.SetPolicies(
            ManagementPortal.AccessPolicy,
            Permissions.CreateUser.PolicyName,
            Permissions.GetUsers.PolicyName,
            Permissions.ViewBackgroundJobsDashboard.PolicyName,
            Permissions.ClearCache.PolicyName);

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.FindAll("a.account-dropdown-link").Select(link => link.GetAttribute("href"))
            .ShouldBe(["/management", "/account/change-password", "/account/two-factor", "/account/logout"]);
        cut.FindAll("button.account-dropdown-link").ShouldNotContain(button => button.TextContent == "Clear Cache");
    }

    [Fact(DisplayName = "Should show the Management link first to someone who may open the portal")]
    public void Render_ShouldShowManagementLink_WhenPersonMayOpenPortal()
    {
        // Arrange
        _authContext.SetAuthorized("staff@example.com");
        _authContext.SetPolicies(ManagementPortal.AccessPolicy);

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        var link = cut.Find("a[href='/management']");
        link.TextContent.ShouldBe("Management Portal");
        link.GetAttribute("data-enhance-nav").ShouldBe("false");
        cut.FindAll("a.account-dropdown-link")[0].ShouldBe(link);
    }

    [Fact(DisplayName = "Should not show the Management link to anyone else")]
    public void Render_ShouldNotShowManagementLink_WhenPersonMayNotOpenPortal()
    {
        // Arrange
        _authContext.SetAuthorized("staff@example.com");
        _authContext.SetPolicies(Permissions.CreateUser.PolicyName);

        // Act
        var cut = _ctx.Render<AccountMenu>();

        // Assert
        cut.FindAll("a[href='/management']").ShouldBeEmpty();
    }
}