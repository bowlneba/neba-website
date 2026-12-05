using System.Net;
using System.Security.Claims;

using Bunit;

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
    }
}
