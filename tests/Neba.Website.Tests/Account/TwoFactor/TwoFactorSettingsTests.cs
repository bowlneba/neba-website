using System.Net;
using System.Reflection;

using Bunit;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;
using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;
using Neba.Api.Contracts.Security.StartTwoFactorSetup;
using Neba.Api.Contracts.Security.TurnOffTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Components;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.TwoFactor.TwoFactorSettings")]
public sealed class TwoFactorSettingsTests : IDisposable
{
    private const string TypedPassword = "typed-by-dana";
    private const string TypedCode = "654321";
    private const string LogInAgain = ".two-factor-log-in-again";

    private TwoFactorPageHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "The page should need a signed-in user and never prerender its secrets")]
    public void Page_ShouldRequireSignInAndSkipPrerendering()
    {
        // Arrange
        var page = typeof(TwoFactorSettings);

        // Act
        var authorize = page.GetCustomAttribute<AuthorizeAttribute>();
        var renderMode = page.GetCustomAttribute<RenderModeAttribute>();

        // Assert
        authorize.ShouldNotBeNull();
        renderMode.ShouldNotBeNull().Mode.ShouldBeOfType<InteractiveServerRenderMode>().Prerender.ShouldBeFalse();
    }

    [Theory(DisplayName = "The action in the address should open its step only when it fits the status")]
    [InlineData("turn-on", false, "Password", false, TestDisplayName = "Turn on while off")]
    [InlineData("turn-off", true, "Turn off two-factor sign-in", false, TestDisplayName = "Turn off while on")]
    [InlineData("turn-off", false, "Off for", true, TestDisplayName = "Turn off while already off")]
    public void Render_ShouldOpenStep_ForAction(string action, bool isEnabled, string expected, bool offersTurnOn)
    {
        // Arrange
        var status = isEnabled ? GetTwoFactorStatusResponseFactory.Create() : GetTwoFactorStatusResponseFactory.CreateOff();
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(status));
        _host.Ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/account/two-factor?action=" + action);

        // Act
        var cut = _host.Ctx.Render<TwoFactorSettings>();

        // Assert
        cut.Markup.ShouldContain(expected);
        cut.FindAll(".two-factor-turn-on").Count.ShouldBe(offersTurnOn ? 1 : 0);
    }

    [Fact(DisplayName = "Should show a skeleton while the status loads")]
    public void Render_ShouldShowSkeleton_WhileLoading()
    {
        // Arrange
        var answer = new TaskCompletionSource<Refit.IApiResponse<GetTwoFactorStatusResponse>>();
        _host.Api.Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>())).Returns(answer.Task);

        // Act
        var cut = _host.Ctx.Render<TwoFactorSettings>();

        // Assert
        cut.WaitForAssertion(() => cut.Find("[aria-busy=true]").GetAttribute("aria-label").ShouldBe("Loading two-factor sign-in"));
    }

    [Fact(DisplayName = "A failed load should offer to try again")]
    public async Task Retry_ShouldLoadAgain_AfterAFailure()
    {
        // Arrange
        _host.Api
            .SetupSequence(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<GetTwoFactorStatusResponse>(HttpStatusCode.InternalServerError))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.CreateOff()));
        var cut = _host.Ctx.Render<TwoFactorSettings>();
        cut.Markup.ShouldContain("Unable to Load Two-Factor Sign-In");

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-retry").Click());

        // Assert
        cut.Find(".two-factor-turn-on").ShouldNotBeNull();
        cut.Markup.ShouldContain("Off for " + TwoFactorPageHost.Email);
    }

    [Theory(DisplayName = "A session that used only a password should be asked to sign in again")]
    [InlineData(true, "This session signed in with a code", 0, TestDisplayName = "With a code")]
    [InlineData(false, "Sign in again to finish", 1, TestDisplayName = "Password only")]
    public void Render_ShouldDescribeTheSession(bool signedInWithCode, string title, int signInLinks)
    {
        // Arrange
        _host.Dispose();
        _host = new TwoFactorPageHost(signedInWithCode);
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create(recoveryCodesRemaining: 7));

        // Act
        var cut = _host.Ctx.Render<TwoFactorSettings>();

        // Assert
        cut.Find(".two-factor-item-session .two-factor-item-title").TextContent.ShouldBe(title);
        cut.FindAll("a.two-factor-sign-in-again").Count.ShouldBe(signInLinks);
        cut.Find(".two-factor-pips").GetAttribute("aria-label").ShouldBe("7 of 10 left");
        cut.FindAll(".two-factor-pip-used").Count.ShouldBe(3);
    }

    [Fact(DisplayName = "Having no recovery codes left should be called out")]
    public void Render_ShouldWarn_WhenNoRecoveryCodesAreLeft()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create(recoveryCodesRemaining: 0));

        // Act
        var cut = _host.Ctx.Render<TwoFactorSettings>();

        // Assert
        cut.Find(".two-factor-item-codes.two-factor-item-hot .two-factor-item-title").TextContent.ShouldBe("No recovery codes left");
    }

    [Fact(DisplayName = "Confirming should switch the session, show the codes and wait for them to be saved")]
    public async Task Confirm_ShouldShowCodes_AndGateTheNextStep()
    {
        // Arrange
        ConfirmTwoFactorSetupRequest? sent = null;
        var cookieWrites = 0;
        SetUpConfirm(_host.Responses.Ok(ConfirmTwoFactorSetupResponseFactory.Create(accessToken: "new-access", refreshToken: "new-refresh")))
            .Callback<ConfirmTwoFactorSetupRequest, CancellationToken>((request, _) => sent = request);
        _host.CookieSync
            .Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>()))
            .Callback<SessionTokens, CancellationToken>((_, _) => cookieWrites++)
            .ReturnsAsync(true);
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);

        // Assert
        sent.ShouldNotBeNull().Confirmation.Code.ShouldBe(TypedCode);
        _host.TokenCache.AccessToken.ShouldBe("new-access");
        _host.TokenCache.RefreshToken.ShouldBe("new-refresh");
        cookieWrites.ShouldBe(1);
        cut.FindAll("li[data-code]").Count.ShouldBe(2);
        cut.Markup.ShouldContain("Two-factor sign-in is on. Your other sessions have been signed out.");
        cut.Find("button.two-factor-sign-in-again").HasAttribute("disabled").ShouldBeTrue();
        cut.FindAll(LogInAgain).ShouldBeEmpty();
        var guard = cut.FindComponent<DirtyFormGuard>().Instance;
        guard.IsDirty.ShouldBeTrue();
        guard.Message.ShouldBe("Leave without saving your codes? They won't be shown again.");

        await cut.InvokeAsync(() => cut.Find("input.recovery-saved").Change(true));
        cut.Find("a.two-factor-sign-in-again").GetAttribute("href").ShouldBe("/account/login?ReturnUrl=%2Faccount%2Ftwo-factor");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    [Fact(DisplayName = "A cookie that couldn't be written should still show the codes, then offer to log in again")]
    public async Task Confirm_ShouldStillShowCodes_WhenTheCookieIsNotWritten()
    {
        // Arrange
        SetUpConfirm(_host.Responses.Ok(ConfirmTwoFactorSetupResponseFactory.Create()));
        SetUpPersist(false);
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);
        await cut.InvokeAsync(() => cut.Find("input.recovery-saved").Change(true));

        // Assert
        cut.FindAll("li[data-code]").Count.ShouldBe(2);
        cut.Find(LogInAgain).GetAttribute("href").ShouldBe("/account/logout");
    }

    [Fact(DisplayName = "A wrong code should be said beside the field and cleared")]
    public async Task Confirm_ShouldReportAWrongCode()
    {
        // Arrange
        SetUpConfirm(await _host.Responses.ProblemAsync<ConfirmTwoFactorSetupResponse>(HttpStatusCode.UnprocessableEntity, "That code is incorrect.", "code"));
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("That code is incorrect.");
        cut.Find("#two-factor-code").GetAttribute("value").ShouldBeNullOrEmpty();
    }

    [Fact(DisplayName = "A conflict while still off should go back to the password step")]
    public async Task Confirm_ShouldStartAgain_OnAConflictWhileOff()
    {
        // Arrange
        SetUpConfirm(await _host.Responses.ProblemAsync<ConfirmTwoFactorSetupResponse>(HttpStatusCode.Conflict, "Start again."));
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Start again.");
        cut.Find("#two-factor-password").ShouldNotBeNull();
    }

    [Theory(DisplayName = "A failure while still off should stay on the code with a general message")]
    [InlineData(HttpStatusCode.TooManyRequests, TestDisplayName = "429")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "500")]
    public async Task Confirm_ShouldStay_WhenTheCallFails(HttpStatusCode status)
    {
        // Arrange
        SetUpConfirm(_host.Responses.Failed<ConfirmTwoFactorSetupResponse>(status));
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Something went wrong. Please try again.");
        cut.Find("svg.two-factor-qr").ShouldNotBeNull();
    }

    [Fact(DisplayName = "A lost answer after two-factor came on should say the codes never arrived")]
    public async Task Confirm_ShouldSayCodesWereLost_WhenTheOutcomeTurnsOutToBeOn()
    {
        // Arrange
        _host.Api
            .Setup(x => x.ConfirmTwoFactorSetupAsync(It.IsAny<ConfirmTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("connection lost"));
        var cut = await RenderSetupStepAsync(then: GetTwoFactorStatusResponseFactory.Create());

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Two-factor is on but your codes were not received. Sign in again, then make new recovery codes.");
        cut.Find(".two-factor-turn-off").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Nothing typed or returned should reach a log")]
    public async Task Confirm_ShouldLogNoSecrets_WhenItFails()
    {
        // Arrange
        var logger = new FakeLogger<ApiExecutor>();
        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);
        _host.Ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), logger));
        SetUpConfirm(_host.Responses.Failed<ConfirmTwoFactorSetupResponse>(HttpStatusCode.InternalServerError));
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);

        // Assert
        var logged = string.Join('\n', logger.Collector.GetSnapshot().Select(record => record.Message));
        logged.ShouldNotBeEmpty();
        logged.ShouldNotContain(TypedCode);
        logged.ShouldNotContain(TypedPassword);
        logged.ShouldNotContain(StartTwoFactorSetupResponseFactory.ValidSharedKey);
    }

    [Fact(DisplayName = "New codes should need both fields before anything is sent")]
    public async Task NewCodes_ShouldRefuseEmptyFields()
    {
        // Arrange
        var cut = await RenderProofStepAsync(".two-factor-new-codes");

        // Act
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        // Assert
        cut.Find("#two-factor-password-error").TextContent.ShouldBe("Enter your password.");
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("Enter the code your app shows now.");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeFalse();
    }

    [Fact(DisplayName = "New codes should be shown, saved and then lead back to the status")]
    public async Task NewCodes_ShouldShowCodesThenReload()
    {
        // Arrange
        ReplaceRecoveryCodesRequest? sent = null;
        SetUpReplace(_host.Responses.Ok(ReplaceRecoveryCodesResponseFactory.Create(accessToken: "new-access")))
            .Callback<ReplaceRecoveryCodesRequest, CancellationToken>((request, _) => sent = request);
        SetUpPersist(true);
        var cut = await RenderProofStepAsync(".two-factor-new-codes");
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Act
        await ProveAsync(cut);

        // Assert
        var request = sent.ShouldNotBeNull();
        request.Proof.Password.ShouldBe(TypedPassword);
        request.Proof.Code.ShouldBe(TypedCode);
        request.Proof.IsRecoveryCode.ShouldBeTrue();
        _host.TokenCache.AccessToken.ShouldBe("new-access");
        cut.Find("button.two-factor-done").HasAttribute("disabled").ShouldBeTrue();

        await cut.InvokeAsync(() => cut.Find("input.recovery-saved").Change(true));
        await cut.InvokeAsync(() => cut.Find("button.two-factor-done").Click());
        cut.Find(".two-factor-turn-off").ShouldNotBeNull();
        cut.FindAll("li[data-code]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "New codes with a lost answer should say to make them again")]
    public async Task NewCodes_ShouldSayToTryAgain_WhenTheOutcomeIsUnknown()
    {
        // Arrange
        SetUpReplace(_host.Responses.Failed<ReplaceRecoveryCodesResponse>(HttpStatusCode.InternalServerError));
        var cut = await RenderProofStepAsync(".two-factor-new-codes");

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Your new codes may not have been received. Make new recovery codes again.");
        cut.Find(".two-factor-turn-off").ShouldNotBeNull();
    }

    [Fact(DisplayName = "New codes when two-factor is already off should show it as off")]
    public async Task NewCodes_ShouldShowOff_OnAConflict()
    {
        // Arrange
        SetUpReplace(await _host.Responses.ProblemAsync<ReplaceRecoveryCodesResponse>(HttpStatusCode.Conflict, "Two-factor sign-in is not on."));
        var cut = await RenderProofStepAsync(".two-factor-new-codes", then: GetTwoFactorStatusResponseFactory.CreateOff());

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Two-factor sign-in is not on.");
        cut.Find(".two-factor-turn-on").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Turning off should send the proof, switch the session and show it as off")]
    public async Task TurnOff_ShouldSwitchTheSession()
    {
        // Arrange
        TurnOffTwoFactorRequest? sent = null;
        SetUpTurnOff(_host.Responses.Ok(TurnOffTwoFactorResponseFactory.Create(accessToken: "new-access")))
            .Callback<TurnOffTwoFactorRequest, CancellationToken>((request, _) => sent = request);
        SetUpPersist(true);
        var cut = await RenderProofStepAsync(".two-factor-turn-off");

        // Act
        await ProveAsync(cut);

        // Assert
        var request = sent.ShouldNotBeNull();
        request.Proof.Password.ShouldBe(TypedPassword);
        request.Proof.Code.ShouldBe(TypedCode);
        request.Proof.IsRecoveryCode.ShouldBeFalse();
        _host.TokenCache.AccessToken.ShouldBe("new-access");
        cut.Markup.ShouldContain("Two-factor sign-in is off. Your other sessions have been signed out.");
        cut.Find(".two-factor-turn-on").ShouldNotBeNull();
        cut.FindAll(LogInAgain).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Turning off what is already off should leave the session alone")]
    public async Task TurnOff_ShouldKeepTheSession_OnNoContent()
    {
        // Arrange
        SetUpTurnOff(_host.Responses.NoContent<TurnOffTwoFactorResponse>());
        var cut = await RenderProofStepAsync(".two-factor-turn-off", then: GetTwoFactorStatusResponseFactory.CreateOff());

        // Act
        await ProveAsync(cut);

        // Assert
        _host.TokenCache.IsSeeded.ShouldBeFalse();
        _host.CookieSync.VerifyNoOtherCalls();
        cut.Find(".two-factor-turn-on").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Turning off with a cookie that couldn't be written should offer to log in again")]
    public async Task TurnOff_ShouldOfferLogInAgain_WhenTheCookieIsNotWritten()
    {
        // Arrange
        SetUpTurnOff(_host.Responses.Ok(TurnOffTwoFactorResponseFactory.Create()));
        SetUpPersist(false);
        var cut = await RenderProofStepAsync(".two-factor-turn-off");

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Markup.ShouldContain("We couldn't refresh your session.");
        cut.Find(LogInAgain).GetAttribute("href").ShouldBe("/account/logout");
    }

    [Fact(DisplayName = "A wrong code when turning off should be said beside the field")]
    public async Task TurnOff_ShouldReportAWrongCode()
    {
        // Arrange
        SetUpTurnOff(await _host.Responses.ProblemAsync<TurnOffTwoFactorResponse>(HttpStatusCode.UnprocessableEntity, "That code is incorrect.", "code"));
        var cut = await RenderProofStepAsync(".two-factor-turn-off");

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("That code is incorrect.");
        cut.FindComponent<DirtyFormGuard>().Instance.IsDirty.ShouldBeTrue();
    }

    [Fact(DisplayName = "A locked account when turning off should stay on the form and say why")]
    public async Task TurnOff_ShouldStay_OnAConflictWhileOn()
    {
        // Arrange
        SetUpTurnOff(await _host.Responses.ProblemAsync<TurnOffTwoFactorResponse>(HttpStatusCode.Conflict, "Your account is locked."));
        var cut = await RenderProofStepAsync(".two-factor-turn-off");

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Your account is locked.");
        cut.Find("button.two-factor-submit").ShouldNotBeNull();
    }

    [Fact(DisplayName = "A lost answer after two-factor went off should say the session may be stale")]
    public async Task TurnOff_ShouldOfferLogInAgain_WhenTheOutcomeTurnsOutToBeOff()
    {
        // Arrange
        SetUpTurnOff(_host.Responses.Failed<TurnOffTwoFactorResponse>(HttpStatusCode.InternalServerError));
        var cut = await RenderProofStepAsync(".two-factor-turn-off", then: GetTwoFactorStatusResponseFactory.CreateOff());

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Two-factor sign-in is off, but your session may not have been updated.");
        cut.Find(LogInAgain).ShouldNotBeNull();
    }

    // The sign-out is a navigation, so the unsaved-changes prompt holds it like any other while a field is filled.
    [Fact(DisplayName = "A dead session should head for sign-out, through the unsaved-changes prompt")]
    public async Task TurnOff_ShouldSignOut_OnUnauthorized()
    {
        // Arrange
        SetUpTurnOff(_host.Responses.Failed<TurnOffTwoFactorResponse>(HttpStatusCode.Unauthorized));
        var cut = await RenderProofStepAsync(".two-factor-turn-off");

        // Act
        await ProveAsync(cut);
        var prompt = cut.FindComponent<DirtyFormGuard>().FindComponent<ConfirmActionModal>().Instance;
        var wasAsked = prompt.IsOpen;
        await cut.InvokeAsync(() => prompt.OnConfirm.InvokeAsync());

        // Assert
        wasAsked.ShouldBeTrue();
        _host.Ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/account/logout");
        cut.Markup.ShouldNotContain("Something went wrong.");
    }

    [Theory(DisplayName = "A load refused with a reason should repeat it")]
    [InlineData(HttpStatusCode.Conflict, TestDisplayName = "409")]
    [InlineData(HttpStatusCode.UnprocessableEntity, TestDisplayName = "422")]
    public async Task Load_ShouldRepeatTheReason(HttpStatusCode status)
    {
        // Arrange
        _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(await _host.Responses.ProblemAsync<GetTwoFactorStatusResponse>(status, "Not right now."));

        // Act
        var cut = _host.Ctx.Render<TwoFactorSettings>();

        // Assert
        cut.Markup.ShouldContain("Unable to Load Two-Factor Sign-In");
        cut.Markup.ShouldContain("Not right now.");
    }

    [Fact(DisplayName = "A refusal that names no field should be said above the form")]
    public async Task Confirm_ShouldSayTheReason_WhenNoFieldIsNamed()
    {
        // Arrange
        SetUpConfirm(await _host.Responses.ProblemAsync<ConfirmTwoFactorSetupResponse>(HttpStatusCode.UnprocessableEntity, "That could not be done."));
        var cut = await RenderSetupStepAsync();

        // Act
        await ConfirmAsync(cut);

        // Assert
        cut.Markup.ShouldContain("That could not be done.");
        cut.FindAll("#two-factor-code-error").ShouldBeEmpty();
    }

    [Fact(DisplayName = "An empty setup code should be refused beside the field without a call")]
    public async Task Confirm_ShouldRefuseAnEmptyCode()
    {
        // Arrange
        var cut = await RenderSetupStepAsync();

        // Act
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("Enter the code your app shows now.");
        cut.Markup.ShouldNotContain("Something went wrong.");
    }

    [Fact(DisplayName = "An empty recovery code should ask for a saved code")]
    public async Task NewCodes_ShouldAskForASavedCode()
    {
        // Arrange
        var cut = await RenderProofStepAsync(".two-factor-new-codes");
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Act
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("Enter one of your saved codes.");
    }

    [Fact(DisplayName = "Switching the kind of code should drop the error about the other one")]
    public async Task NewCodes_ShouldDropTheCodeError_OnSwitch()
    {
        // Arrange
        var cut = await RenderProofStepAsync(".two-factor-new-codes");
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Assert
        cut.FindAll("#two-factor-code-error").ShouldBeEmpty();
        cut.Find("#two-factor-password-error").TextContent.ShouldBe("Enter your password.");
    }

    [Fact(DisplayName = "New codes with a cookie that couldn't be written should offer to log in again, and warn after Done")]
    public async Task NewCodes_ShouldKeepTheWarning_WhenTheCookieIsNotWritten()
    {
        // Arrange
        SetUpReplace(_host.Responses.Ok(ReplaceRecoveryCodesResponseFactory.Create()));
        SetUpPersist(false);
        var cut = await RenderProofStepAsync(".two-factor-new-codes");
        await ProveAsync(cut);
        await cut.InvokeAsync(() => cut.Find("input.recovery-saved").Change(true));
        var link = cut.Find(LogInAgain).GetAttribute("href");

        // Act
        await cut.InvokeAsync(() => cut.Find("button.two-factor-done").Click());

        // Assert
        link.ShouldBe("/account/logout");
        cut.Markup.ShouldContain("We couldn't refresh your session.");
        cut.Find(LogInAgain).ShouldNotBeNull();
    }

    [Fact(DisplayName = "Done should keep the codes on screen until the status arrives, then focus the new heading")]
    public async Task Done_ShouldWaitForTheStatus()
    {
        // Arrange
        var reload = new TaskCompletionSource<Refit.IApiResponse<GetTwoFactorStatusResponse>>();
        _host.Api
            .SetupSequence(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.Create()))
            .Returns(reload.Task);
        SetUpReplace(_host.Responses.Ok(ReplaceRecoveryCodesResponseFactory.Create()));
        SetUpPersist(true);
        var cut = _host.Ctx.Render<TwoFactorSettings>();
        await cut.InvokeAsync(() => cut.Find(".two-factor-new-codes").Click());
        await ProveAsync(cut);
        await cut.InvokeAsync(() => cut.Find("input.recovery-saved").Change(true));

        // Act
        await cut.InvokeAsync(() => cut.Find("button.two-factor-done").Click());
        await Task.Delay(TimeSpan.FromMilliseconds(250), Xunit.TestContext.Current.CancellationToken);
        var codesWhileWaiting = cut.FindAll("li[data-code]").Count;
        var doneDisabled = cut.Find("button.two-factor-done").HasAttribute("disabled");
        var focusesBefore = _host.Ctx.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Count;
        await cut.InvokeAsync(() => reload.SetResult(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.Create())));

        // Assert
        codesWhileWaiting.ShouldBe(2);
        doneDisabled.ShouldBeTrue();
        await cut.WaitForAssertionAsync(() => cut.Find(".two-factor-turn-off").ShouldNotBeNull());
        await cut.WaitForAssertionAsync(() => _host.Ctx.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Count.ShouldBeGreaterThan(focusesBefore));
    }

    [Fact(DisplayName = "Turning off what is already off should keep the form until the status arrives")]
    public async Task TurnOff_ShouldWaitForTheStatus_OnNoContent()
    {
        // Arrange
        var reload = new TaskCompletionSource<Refit.IApiResponse<GetTwoFactorStatusResponse>>();
        _host.Api
            .SetupSequence(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.Create()))
            .Returns(reload.Task);
        SetUpTurnOff(_host.Responses.NoContent<TurnOffTwoFactorResponse>());
        var cut = _host.Ctx.Render<TwoFactorSettings>();
        await cut.InvokeAsync(() => cut.Find(".two-factor-turn-off").Click());

        // Act
        await ProveAsync(cut);
        await Task.Delay(TimeSpan.FromMilliseconds(250), Xunit.TestContext.Current.CancellationToken);
        var formWhileWaiting = cut.FindAll("button.two-factor-submit").Count;
        await cut.InvokeAsync(() => reload.SetResult(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.CreateOff())));

        // Assert
        formWhileWaiting.ShouldBe(1);
        await cut.WaitForAssertionAsync(() => cut.Find(".two-factor-turn-on").ShouldNotBeNull());
    }

    [Theory(DisplayName = "A turn off with no clear answer while two-factor is still on should stay on the form")]
    [InlineData(HttpStatusCode.OK, TestDisplayName = "200 without a body")]
    [InlineData(HttpStatusCode.InternalServerError, TestDisplayName = "500")]
    public async Task TurnOff_ShouldStay_WhenTheStatusIsStillOn(HttpStatusCode status)
    {
        // Arrange
        SetUpTurnOff(status == HttpStatusCode.OK
            ? _host.Responses.NoContent<TurnOffTwoFactorResponse>(HttpStatusCode.OK)
            : _host.Responses.Failed<TurnOffTwoFactorResponse>(status));
        var cut = await RenderProofStepAsync(".two-factor-turn-off");

        // Act
        await ProveAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Something went wrong. Please try again.");
        cut.Find("button.two-factor-submit").ShouldNotBeNull();
        cut.FindAll(LogInAgain).ShouldBeEmpty();
    }

    [Fact(DisplayName = "Nothing more should be sent or cancelled while the new session is being saved")]
    public async Task TurnOff_ShouldStayBusy_WhileTheCookieIsWritten()
    {
        // Arrange
        var written = new TaskCompletionSource<bool>();
        var calls = 0;
        SetUpTurnOff(_host.Responses.Ok(TurnOffTwoFactorResponseFactory.Create()))
            .Callback<TurnOffTwoFactorRequest, CancellationToken>((_, _) => calls++);
        _host.CookieSync
            .Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>()))
            .Returns(written.Task);
        var cut = await RenderProofStepAsync(".two-factor-turn-off");
        await ProveAsync(cut);

        // Act
        await cut.InvokeAsync(() => cut.Find("form").Submit());
        var submitDisabled = cut.Find("button.two-factor-submit").HasAttribute("disabled");
        var cancelDisabled = cut.Find("button.two-factor-cancel").HasAttribute("disabled");
        await cut.InvokeAsync(() => written.SetResult(true));

        // Assert
        calls.ShouldBe(1);
        submitDisabled.ShouldBeTrue();
        cancelDisabled.ShouldBeTrue();
        await cut.WaitForAssertionAsync(() => cut.Find(".two-factor-turn-on").ShouldNotBeNull());
    }

    private void SetUpStatus(GetTwoFactorStatusResponse first, GetTwoFactorStatusResponse? then = null)
        => _host.Api
            .SetupSequence(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(first))
            .ReturnsAsync(_host.Responses.Ok(then ?? first));

    private Moq.Language.Flow.IReturnsResult<ISecurityApi> SetUpConfirm(Refit.IApiResponse<ConfirmTwoFactorSetupResponse> answer)
        => _host.Api
            .Setup(x => x.ConfirmTwoFactorSetupAsync(It.IsAny<ConfirmTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private Moq.Language.Flow.IReturnsResult<ISecurityApi> SetUpReplace(Refit.IApiResponse<ReplaceRecoveryCodesResponse> answer)
        => _host.Api
            .Setup(x => x.ReplaceRecoveryCodesAsync(It.IsAny<ReplaceRecoveryCodesRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private Moq.Language.Flow.IReturnsResult<ISecurityApi> SetUpTurnOff(Refit.IApiResponse<TurnOffTwoFactorResponse> answer)
        => _host.Api
            .Setup(x => x.TurnOffTwoFactorAsync(It.IsAny<TurnOffTwoFactorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private void SetUpPersist(bool written)
        => _host.CookieSync
            .Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(written);

    private async Task<IRenderedComponent<TwoFactorSettings>> RenderSetupStepAsync(GetTwoFactorStatusResponse? then = null)
    {
        SetUpStatus(GetTwoFactorStatusResponseFactory.CreateOff(), then);
        _host.Api
            .Setup(x => x.StartTwoFactorSetupAsync(It.IsAny<StartTwoFactorSetupRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(StartTwoFactorSetupResponseFactory.Create()));

        var cut = _host.Ctx.Render<TwoFactorSettings>();
        await cut.InvokeAsync(() => cut.Find(".two-factor-turn-on").Click());
        await cut.InvokeAsync(() => cut.Find("#two-factor-password").Input(TypedPassword));
        await cut.InvokeAsync(() => cut.Find("form").Submit());

        return cut;
    }

    private static async Task ConfirmAsync(IRenderedComponent<TwoFactorSettings> cut)
    {
        await cut.InvokeAsync(() => cut.Find("#two-factor-code").Input(TypedCode));
        await cut.InvokeAsync(() => cut.Find("form").Submit());
    }

    private async Task<IRenderedComponent<TwoFactorSettings>> RenderProofStepAsync(string button, GetTwoFactorStatusResponse? then = null)
    {
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create(), then);
        var cut = _host.Ctx.Render<TwoFactorSettings>();
        await cut.InvokeAsync(() => cut.Find(button).Click());

        return cut;
    }

    private static async Task ProveAsync(IRenderedComponent<TwoFactorSettings> cut)
    {
        await cut.InvokeAsync(() => cut.Find("#two-factor-password").Input(TypedPassword));
        await cut.InvokeAsync(() => cut.Find("#two-factor-code").Input(TypedCode));
        await cut.InvokeAsync(() => cut.Find("form").Submit());
    }
}