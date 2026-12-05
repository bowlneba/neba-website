using System.Net;
using System.Reflection;
using System.Security.Claims;

using Bunit;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Account.Profile;
using Neba.Website.Tests.Account.TwoFactor;

namespace Neba.Website.Tests.Account.Profile;

[UnitTest]
[Component("Website.Account.Profile.MyAccount")]
public sealed class MyAccountTests : IDisposable
{
    private readonly TwoFactorPageHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Should show the email, the roles and the change password link")]
    public void Render_ShouldShowDetails_ForSignedInUser()
    {
        // Arrange
        _host.Auth.SetClaims(
            new Claim(ClaimTypes.Email, TwoFactorPageHost.Email),
            new Claim(ClaimTypes.Role, "Webmaster"),
            new Claim(ClaimTypes.Role, "Admin"));
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.CreateOff()));

        // Act
        var cut = _host.Ctx.Render<MyAccount>();

        // Assert
        cut.Find(".my-account-email").TextContent.ShouldBe(TwoFactorPageHost.Email);
        cut.Find(".my-account-roles").TextContent.ShouldBe("Admin, Webmaster");
        cut.Find(".my-account-password").GetAttribute("href").ShouldBe("/account/change-password");
    }

    [Theory(DisplayName = "Should offer to set up or turn off two-factor to match its state")]
    [InlineData(false, "Set up two-factor", "/account/two-factor?action=turn-on", TestDisplayName = "Off")]
    [InlineData(true, "Turn off two-factor", "/account/two-factor?action=turn-off", TestDisplayName = "On")]
    public void Render_ShouldOfferTwoFactorAction_ForStatus(bool isEnabled, string label, string href)
    {
        // Arrange
        var status = isEnabled ? GetTwoFactorStatusResponseFactory.Create() : GetTwoFactorStatusResponseFactory.CreateOff();
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(status));

        // Act
        var cut = _host.Ctx.Render<MyAccount>();

        // Assert
        var link = cut.Find(".my-account-two-factor");
        link.TextContent.ShouldBe(label);
        link.GetAttribute("href").ShouldBe(href);
        cut.Find(".my-account-two-factor-state").TextContent.ShouldBe(isEnabled ? "On" : "Off");
        cut.FindAll("a.my-account-recovery-codes").Select(a => a.GetAttribute("href"))
            .ShouldBe(isEnabled ? ["/account/two-factor"] : []);
    }

    [Fact(DisplayName = "Should still link to two-factor settings when the status cannot be read")]
    public void Render_ShouldLinkToSettings_WhenStatusFails()
    {
        // Arrange
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<Neba.Api.Contracts.Security.GetTwoFactorStatus.GetTwoFactorStatusResponse>(HttpStatusCode.InternalServerError));

        // Act
        var cut = _host.Ctx.Render<MyAccount>();

        // Assert
        cut.Find(".my-account-two-factor").GetAttribute("href").ShouldBe("/account/two-factor");
        cut.FindAll(".my-account-item-note")[^1].TextContent.ShouldBe("We couldn't check whether it is on.");
    }

    [Fact(DisplayName = "A user with no role should be shown as having none")]
    public void Render_ShouldSayNone_WhenTheUserHasNoRole()
    {
        // Arrange
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.CreateOff()));

        // Act
        var cut = _host.Ctx.Render<MyAccount>();

        // Assert
        cut.Find(".my-account-roles").TextContent.ShouldBe("None");
    }

    [Fact(DisplayName = "Should show a skeleton while two-factor is being checked")]
    public void Render_ShouldShowSkeleton_WhileChecking()
    {
        // Arrange
        var answer = new TaskCompletionSource<Refit.IApiResponse<Neba.Api.Contracts.Security.GetTwoFactorStatus.GetTwoFactorStatusResponse>>();
        _host.Api.Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>())).Returns(answer.Task);

        // Act
        var cut = _host.Ctx.Render<MyAccount>();

        // Assert
        cut.WaitForAssertion(() => cut.Find("[aria-busy=true]").GetAttribute("aria-label").ShouldBe("Checking two-factor sign-in"));
        cut.FindAll(".my-account-two-factor").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The page should need a signed-in user and not prerender")]
    public void Page_ShouldRequireSignInAndSkipPrerendering()
    {
        // Arrange
        var page = typeof(MyAccount);

        // Act
        var authorize = page.GetCustomAttribute<AuthorizeAttribute>();
        var renderMode = page.GetCustomAttribute<RenderModeAttribute>();

        // Assert
        authorize.ShouldNotBeNull();
        renderMode.ShouldNotBeNull().Mode.ShouldBeOfType<InteractiveServerRenderMode>().Prerender.ShouldBeFalse();
    }
}
