using System.Net;

using Bunit;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Components;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.TwoFactor.TwoFactorSetup")]
public sealed class TwoFactorSetupTests : IDisposable
{
    private const string TypedPassword = "typed-by-dana";

    private readonly TwoFactorPageHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Turning on should first ask for the password")]
    public async Task TurnOn_ShouldAskForThePassword()
    {
        // Arrange
        var cut = RenderOff();

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-turn-on").Click());

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Turn on two-factor sign-in");
        cut.Find("#two-factor-password").GetAttribute("autocomplete").ShouldBe("current-password");
        cut.Find("h1").GetAttribute("tabindex").ShouldBe("-1");
        _host.Ctx.JSInterop.VerifyFocusAsyncInvoke();
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    [Fact(DisplayName = "An empty password should be refused beside the field without a call")]
    public async Task Continue_ShouldRefuseAnEmptyPassword()
    {
        // Arrange
        var cut = await RenderPasswordStepAsync();

        // Act
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        // Assert
        cut.Find("#two-factor-password-error").TextContent.ShouldBe("Enter your password.");
    }

    [Fact(DisplayName = "The right password should show the QR code, the key in groups of four and the app link")]
    public async Task Continue_ShouldShowTheKey()
    {
        // Arrange
        StartTwoFactorSetupRequest? sent = null;
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .Callback<StartTwoFactorSetupRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(_host.Responses.Ok(StartTwoFactorSetupResponseFactory.Create()));
        var cut = await RenderPasswordStepAsync();

        // Act
        await SubmitPasswordAsync(cut);

        // Assert
        sent.ShouldNotBeNull().Setup.Password.ShouldBe(TypedPassword);
        cut.Find("h1").TextContent.ShouldBe("Add BowlNEBA to your app");
        cut.Find("svg.two-factor-qr").GetAttribute("aria-label").ShouldBe("QR code for your authenticator app");
        cut.Find("svg.two-factor-qr path").GetAttribute("d").ShouldNotBeNullOrEmpty();
        cut.Find(".two-factor-key").TextContent.ShouldBe("JBSW Y3DP EHPK 3PXP JBSW Y3DP EHPK 3PXP");
        cut.Find(".two-factor-key").GetAttribute("data-code").ShouldBe(StartTwoFactorSetupResponseFactory.ValidSharedKey);
        cut.Find("a.two-factor-open-app").GetAttribute("href").ShouldBe(StartTwoFactorSetupResponseFactory.ValidAuthenticatorUri.OriginalString);
        cut.Find("#two-factor-code").GetAttribute("autocomplete").ShouldBe("one-time-code");
        cut.FindAll("#two-factor-password").ShouldBeEmpty();
        _host.Module.VerifyInvoke("initialize");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "Cancel should drop the password and the key")]
    public async Task Cancel_ShouldDropSecrets()
    {
        // Arrange
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(StartTwoFactorSetupResponseFactory.Create()));
        var cut = await RenderPasswordStepAsync();
        await SubmitPasswordAsync(cut);

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-cancel").Click());
        await cut.InvokeAsync(() => cut.Find(".two-factor-turn-on").Click());

        // Assert
        cut.Find("#two-factor-password").GetAttribute("value").ShouldBeNullOrEmpty();
        cut.Markup.ShouldNotContain(StartTwoFactorSetupResponseFactory.ValidSharedKey);
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    [Fact(DisplayName = "A wrong password should be said beside the field")]
    public async Task Continue_ShouldReportAWrongPassword()
    {
        // Arrange
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(await _host.Responses.ProblemAsync<StartTwoFactorSetupResponse>(HttpStatusCode.UnprocessableEntity, "Password is incorrect.", "password"));
        var cut = await RenderPasswordStepAsync();

        // Act
        await SubmitPasswordAsync(cut);

        // Assert
        cut.Find("#two-factor-password-error").TextContent.ShouldBe("Password is incorrect.");
        cut.Find("#two-factor-password").GetAttribute("aria-describedby").ShouldBe("two-factor-password-error");
    }

    [Theory(DisplayName = "A failure that changed nothing should stay on the password step with a general message")]
    [InlineData(HttpStatusCode.TooManyRequests, false, TestDisplayName = "429")]
    [InlineData(HttpStatusCode.InternalServerError, true, TestDisplayName = "500")]
    public async Task Continue_ShouldStay_WhenTheCallFails(HttpStatusCode status, bool readsStatusAgain)
    {
        // Arrange
        var statusReads = 0;
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<StartTwoFactorSetupResponse>(status));
        var cut = await RenderPasswordStepAsync(() => statusReads++);

        // Act
        await SubmitPasswordAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Something went wrong. Please try again.");
        cut.Find("#two-factor-password").ShouldNotBeNull();
        statusReads.ShouldBe(readsStatusAgain ? 2 : 1);
    }

    [Fact(DisplayName = "A conflict because two-factor is already on should show it as on")]
    public async Task Continue_ShouldShowOn_WhenAlreadyOn()
    {
        // Arrange
        _host.Api
            .SetupSequence(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.CreateOff()))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.Create()));
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(await _host.Responses.ProblemAsync<StartTwoFactorSetupResponse>(HttpStatusCode.Conflict, "Two-factor sign-in is already on."));
        var cut = _host.Ctx.Render<TwoFactorSettings>();
        await cut.InvokeAsync(() => cut.Find(".two-factor-turn-on").Click());

        // Act
        await SubmitPasswordAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Two-factor sign-in is already on.");
        cut.Find(".two-factor-turn-off").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Leaving the page should remove the key copy listener")]
    public async Task Dispose_ShouldRemoveTheListener()
    {
        // Arrange
        var cut = await RenderKeyStepAsync();

        // Act
        await _host.Ctx.DisposeComponentsAsync();

        // Assert
        cut.ShouldNotBeNull();
        _host.Wiring.VerifyInvoke("dispose");
    }

    [Fact(DisplayName = "Leaving after the circuit has gone should not throw")]
    public async Task Dispose_ShouldNotThrow_WhenCircuitIsGone()
    {
        // Arrange
        _host.Wiring.SetupVoid("dispose").SetException(new JSDisconnectedException("gone"));
        await RenderKeyStepAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => _host.Ctx.DisposeComponentsAsync());

        // Assert
        exception.ShouldBeNull();
    }

    private async Task<IRenderedComponent<TwoFactorSettings>> RenderKeyStepAsync()
    {
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(StartTwoFactorSetupResponseFactory.Create()));
        var cut = await RenderPasswordStepAsync();
        await SubmitPasswordAsync(cut);

        return cut;
    }

    private IRenderedComponent<TwoFactorSettings> RenderOff(Action? onStatusRead = null)
    {
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .Callback<CancellationToken>(_ => onStatusRead?.Invoke())
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.CreateOff()));

        return _host.Ctx.Render<TwoFactorSettings>();
    }

    private async Task<IRenderedComponent<TwoFactorSettings>> RenderPasswordStepAsync(Action? onStatusRead = null)
    {
        var cut = RenderOff(onStatusRead);
        await cut.InvokeAsync(() => cut.Find(".two-factor-turn-on").Click());

        return cut;
    }

    private static async Task SubmitPasswordAsync(IRenderedComponent<TwoFactorSettings> cut)
    {
        await cut.InvokeAsync(() => cut.Find("#two-factor-password").Input(TypedPassword));
        await cut.InvokeAsync(() => cut.Find("form").Submit());
    }
}