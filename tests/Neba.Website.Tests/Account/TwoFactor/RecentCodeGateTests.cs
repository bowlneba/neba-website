using System.Net;

using Bunit;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Contracts.Security.VerifyTwoFactorCode;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Account.TwoFactor;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.RecentCodeGate")]
public sealed class RecentCodeGateTests : IDisposable
{
    private const string Filed = "filed";

    private readonly TwoFactorPageHost _host = new();
    private int _runs;

    public void Dispose() => _host.Dispose();

    private static Error Refusal
        => Error.Forbidden(AuthenticationMethods.RecentCodeRequiredProblemCode, "This action needs a recent two-factor code.");

    // The action: refused for want of a code until `refusals` runs have passed, then answers Filed.
    private Func<CancellationToken, Task<ErrorOr<string>>> Action(int refusals = 1)
        => _ =>
        {
            _runs++;
            return Task.FromResult<ErrorOr<string>>(_runs <= refusals ? Refusal : Filed);
        };

    private IRenderedComponent<RecentCodeGate> Render()
        => _host.Ctx.Render<RecentCodeGate>(parameters => parameters
            .Add(gate => gate.Activity, "Filing")
            .Add(gate => gate.Verb, "file"));

    private void SetUpStatus(GetTwoFactorStatusResponse status)
        => _host.Api
            .Setup(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(status));

    private void SetUpVerify(params Refit.IApiResponse<VerifyTwoFactorCodeResponse>[] responses)
    {
        var sequence = _host.Api
            .SetupSequence(x => x.VerifyTwoFactorCodeAsync(It.IsAny<VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()));

        foreach (var response in responses)
        {
            sequence = sequence.ReturnsAsync(response);
        }
    }

    private void SetUpCookie(bool saved = true)
        => _host.CookieSync
            .Setup(x => x.PersistAsync(It.IsAny<SessionTokens>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(saved);

    private static void Type(IRenderedComponent<RecentCodeGate> cut, string code)
        => cut.Find("#two-factor-code").Input(code);

    private static Task SubmitAsync(IRenderedComponent<RecentCodeGate> cut)
        => cut.InvokeAsync(() => cut.Find("form").Submit());

    private static Task<ErrorOr<string>> StartAsync(
        IRenderedComponent<RecentCodeGate> cut, Func<CancellationToken, Task<ErrorOr<string>>> action)
        => cut.InvokeAsync(() => cut.Instance.RunAsync(action));

    private static Task WaitForCodeFormAsync(IRenderedComponent<RecentCodeGate> cut)
        => cut.WaitForAssertionAsync(() => cut.Find("#two-factor-code"));

    private Refit.IApiResponse<VerifyTwoFactorCodeResponse> Accepted(string accessToken = "new-access", string refreshToken = "new-refresh")
        => _host.Responses.Ok(VerifyTwoFactorCodeResponseFactory.Create(accessToken: accessToken, refreshToken: refreshToken));

    [Fact(DisplayName = "RunAsync should run the action again with the new session when the code is accepted")]
    public async Task RunAsync_ShouldRunAgainWithNewSession_WhenCodeIsAccepted()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(Accepted());
        SetUpCookie();
        var cut = Render();
        var startingUri = _host.Ctx.Services.GetRequiredService<NavigationManager>().Uri;

        // Act
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "123456");
        await SubmitAsync(cut);
        var result = await run;

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(Filed);
        _runs.ShouldBe(2);
        _host.TokenCache.AccessToken.ShouldBe("new-access");
        _host.TokenCache.RefreshToken.ShouldBe("new-refresh");
        cut.FindAll("#two-factor-code").ShouldBeEmpty();
        _host.Ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldBe(startingUri);
    }

    [Fact(DisplayName = "RunAsync should send an app code as an app code")]
    public async Task RunAsync_ShouldSendTheCode()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        VerifyTwoFactorCodeRequest? sent = null;
        _host.Api
            .Setup(x => x.VerifyTwoFactorCodeAsync(It.IsAny<VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()))
            .Callback<VerifyTwoFactorCodeRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(Accepted());
        SetUpCookie();
        var cut = Render();

        // Act
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "123456");
        await SubmitAsync(cut);
        await run;

        // Assert
        sent.ShouldNotBeNull().Verification.Code.ShouldBe("123456");
        sent.Verification.IsRecoveryCode.ShouldBeFalse();
    }

    [Fact(DisplayName = "RunAsync should send the recovery flag after the person switches to a recovery code")]
    public async Task RunAsync_ShouldSendRecoveryFlag_WhenRecoveryCodeIsUsed()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        VerifyTwoFactorCodeRequest? sent = null;
        _host.Api
            .Setup(x => x.VerifyTwoFactorCodeAsync(It.IsAny<VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()))
            .Callback<VerifyTwoFactorCodeRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(Accepted());
        SetUpCookie();
        var cut = Render();

        // Act
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());
        Type(cut, "ABCDE-FGHJK");
        await SubmitAsync(cut);
        await run;

        // Assert
        sent.ShouldNotBeNull().Verification.IsRecoveryCode.ShouldBeTrue();
        sent.Verification.Code.ShouldBe("ABCDE-FGHJK");
    }

    [Fact(DisplayName = "RunAsync should use the new tokens for later calls")]
    public async Task RunAsync_ShouldUseNewTokens_ForLaterCalls()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(Accepted(accessToken: "second-access", refreshToken: "second-refresh"));
        SetUpCookie();
        var cut = Render();

        // Act
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "123456");
        await SubmitAsync(cut);
        await run;

        // Assert
        _host.TokenCache.AccessToken.ShouldBe("second-access");
        _host.TokenCache.UserId.ShouldBe(VerifyTwoFactorCodeResponseFactory.ValidUserId);
    }

    [Fact(DisplayName = "The prompt should show the title and the help text for an app code")]
    public async Task Prompt_ShouldShowTitleAndHelp()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();

        // Act
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Enter a code to file");
        cut.Markup.ShouldContain("Filing needs a recent code from your authenticator app.");
        cut.Find("#recent-code-help").TextContent.ShouldBe("An app code works once. If you just turned two-factor on, wait for the next code.");
        cut.Find("#two-factor-code").GetAttribute("aria-describedby").ShouldBe("recent-code-help");
        _host.Ctx.JSInterop.VerifyFocusAsyncInvoke();
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        (await run).FirstError.IsRecentCodeRequired.ShouldBeTrue();
    }

    [Fact(DisplayName = "The prompt should change its help text for a recovery code")]
    public async Task Prompt_ShouldChangeHelp_ForARecoveryCode()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Assert
        cut.Find("#recent-code-help").TextContent.ShouldBe("A recovery code works once. We email you when you use one.");
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "The prompt should show a field error and stay open when the code is incorrect")]
    public async Task Prompt_ShouldShowFieldError_WhenCodeIsIncorrect()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(await _host.Responses.ProblemAsync<VerifyTwoFactorCodeResponse>(
            HttpStatusCode.UnprocessableEntity, "That code is incorrect or has already been used.", "code"));
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "000000");

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("That code is incorrect or has already been used.");
        cut.Find("#two-factor-code").GetAttribute("value").ShouldBeNullOrEmpty();
        _runs.ShouldBe(1);
        run.IsCompleted.ShouldBeFalse();
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "The prompt should show an alert and stay open when the account is locked")]
    public async Task Prompt_ShouldShowAlert_WhenLockedOut()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(await _host.Responses.ProblemAsync<VerifyTwoFactorCodeResponse>(
            HttpStatusCode.Conflict, "Too many incorrect attempts. Try again in a few minutes."));
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "000000");

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Too many incorrect attempts. Try again in a few minutes.");
        cut.Find("#two-factor-code").GetAttribute("value").ShouldBeNullOrEmpty();
        _runs.ShouldBe(1);
        run.IsCompleted.ShouldBeFalse();
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "The prompt should show the too-many-tries message and stay open on a 429")]
    public async Task Prompt_ShouldShowAlert_WhenTooManyTries()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(_host.Responses.Failed<VerifyTwoFactorCodeResponse>(HttpStatusCode.TooManyRequests));
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "000000");

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Too many tries. Wait a few minutes and try again.");
        _runs.ShouldBe(1);
        run.IsCompleted.ShouldBeFalse();
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "The prompt should show a generic alert for any other failure")]
    public async Task Prompt_ShouldShowGenericAlert_ForAnotherFailure()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(_host.Responses.Failed<VerifyTwoFactorCodeResponse>(HttpStatusCode.InternalServerError));
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "000000");

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Markup.ShouldContain("Something went wrong. Please try again.");
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "The prompt should stay open with a message when the action is refused again after a correct code")]
    public async Task Prompt_ShouldStayOpenWithMessage_WhenActionIsRefusedAgain()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(Accepted(), Accepted());
        SetUpCookie();
        var cut = Render();
        var run = StartAsync(cut, Action(refusals: 2));
        await WaitForCodeFormAsync(cut);
        Type(cut, "123456");

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Markup.ShouldContain("We couldn't confirm your code. Try again.");
        run.IsCompleted.ShouldBeFalse();
        _runs.ShouldBe(2);

        Type(cut, "654321");
        await SubmitAsync(cut);
        var result = await run;
        result.Value.ShouldBe(Filed);
        _runs.ShouldBe(3);
    }

    [Fact(DisplayName = "RunAsync should return the first refusal untouched when the person cancels")]
    public async Task RunAsync_ShouldReturnFirstRefusal_WhenCancelled()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);

        // Act
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        var result = await run;

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.ShouldBe(Refusal);
        _runs.ShouldBe(1);
        cut.FindAll("#two-factor-code").ShouldBeEmpty();
    }

    [Fact(DisplayName = "RunAsync should return the first refusal untouched when the gate is disposed")]
    public async Task RunAsync_ShouldReturnFirstRefusal_WhenDisposed()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);

        // Act
        await cut.InvokeAsync(cut.Instance.Dispose);
        var result = await run;

        // Assert
        result.FirstError.ShouldBe(Refusal);
        _runs.ShouldBe(1);
    }

    [Fact(DisplayName = "RunAsync should return the first refusal untouched when the caller's token is cancelled")]
    public async Task RunAsync_ShouldReturnFirstRefusal_WhenTheCallerCancels()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        using var source = new CancellationTokenSource();
        var cut = Render();
#pragma warning disable CA2025 // The run is awaited below, before the source is disposed.
        var run = cut.InvokeAsync(() => cut.Instance.RunAsync(Action(), source.Token));
#pragma warning restore CA2025
        await WaitForCodeFormAsync(cut);

        // Act
        await source.CancelAsync();
        var result = await run;

        // Assert
        result.FirstError.ShouldBe(Refusal);
        _runs.ShouldBe(1);
    }

    [Fact(DisplayName = "The prompt should show the set-up notice and no code field when two-factor is off")]
    public async Task Prompt_ShouldShowNotice_WhenTwoFactorIsOff()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.CreateOff());
        var cut = Render();

        // Act
        var run = StartAsync(cut, Action());
        await cut.WaitForAssertionAsync(() => cut.Find("a.neba-btn").GetAttribute("href").ShouldBe("/account/two-factor"));

        // Assert
        cut.Find("strong").TextContent.ShouldBe("Filing needs two-factor sign-in");
        cut.FindAll("#two-factor-code").ShouldBeEmpty();
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        (await run).FirstError.IsRecentCodeRequired.ShouldBeTrue();
    }

    [Fact(DisplayName = "The prompt should offer a retry when the status cannot be read, and show the form after it loads")]
    public async Task Prompt_ShouldOfferRetry_WhenStatusCannotBeRead()
    {
        // Arrange
        _host.Api
            .SetupSequence(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<GetTwoFactorStatusResponse>(HttpStatusCode.InternalServerError))
            .ReturnsAsync(_host.Responses.Ok(GetTwoFactorStatusResponseFactory.Create()));
        var cut = Render();
        var run = StartAsync(cut, Action());
        await cut.WaitForAssertionAsync(() => cut.Markup.ShouldContain("We couldn't check your setting."));

        // Act
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-primary").Click());

        // Assert
        await WaitForCodeFormAsync(cut);
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "RunAsync should return another refusal untouched and never open the prompt")]
    public async Task RunAsync_ShouldReturnUntouched_WhenErrorIsAnotherRefusal()
    {
        // Arrange
        var other = Error.Forbidden("Other.Forbidden", "No.");
        var cut = Render();

        // Act
        var result = await cut.InvokeAsync(() => cut.Instance.RunAsync<string>(_ => Task.FromResult<ErrorOr<string>>(other)));

        // Assert
        result.FirstError.ShouldBe(other);
        cut.FindAll("#two-factor-code").ShouldBeEmpty();
        _host.Api.Verify(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "RunAsync should return a success untouched and never open the prompt")]
    public async Task RunAsync_ShouldReturnUntouched_WhenResultIsSuccess()
    {
        // Arrange
        var cut = Render();

        // Act
        var result = await cut.InvokeAsync(() => cut.Instance.RunAsync<string>(_ => Task.FromResult<ErrorOr<string>>(Filed)));

        // Assert
        result.Value.ShouldBe(Filed);
        _host.Api.Verify(x => x.GetTwoFactorStatusAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "The prompt should keep no code in its markup after it closes")]
    public async Task Prompt_ShouldNotKeepCode_AfterClose()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "987654");

        // Act
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;

        // Assert
        cut.Markup.ShouldNotContain("987654");
        typeof(RecentCodeGate)
            .GetField("_code", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(cut.Instance).ShouldBe(string.Empty);
    }

    [Fact(DisplayName = "An empty code should show a field error and call nothing")]
    public async Task Prompt_ShouldAskForACode_WhenTheFieldIsEmpty()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("Enter the code your app shows now.");
        _host.Api.Verify(x => x.VerifyTwoFactorCodeAsync(It.IsAny<VerifyTwoFactorCodeRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "An empty recovery code should ask for a recovery code")]
    public async Task Prompt_ShouldAskForARecoveryCode_WhenTheFieldIsEmpty()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        var cut = Render();
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Act
        await SubmitAsync(cut);

        // Assert
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("Enter a recovery code.");
        await cut.InvokeAsync(() => cut.Find(".recent-code-actions .neba-btn-secondary").Click());
        await run;
    }

    [Fact(DisplayName = "RunAsync should still succeed when the new session cannot be saved to the cookie")]
    public async Task RunAsync_ShouldSucceed_WhenTheCookieCannotBeSaved()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(Accepted());
        SetUpCookie(saved: false);
        var cut = Render();

        // Act
        var run = StartAsync(cut, Action());
        await WaitForCodeFormAsync(cut);
        Type(cut, "123456");
        await SubmitAsync(cut);
        var result = await run;

        // Assert
        result.Value.ShouldBe(Filed);
        _host.TokenCache.AccessToken.ShouldBe("new-access");
    }

    [Fact(DisplayName = "RunAsync should close the prompt and return the first refusal when the second run throws")]
    public async Task RunAsync_ShouldReturnTheFirstRefusal_WhenTheSecondRunThrows()
    {
        // Arrange
        SetUpStatus(GetTwoFactorStatusResponseFactory.Create());
        SetUpVerify(Accepted());
        SetUpCookie();
        var cut = Render();
        var calls = 0;
        Task<ErrorOr<string>> ThrowsOnSecondRun(CancellationToken _)
            => ++calls == 1
                ? Task.FromResult<ErrorOr<string>>(Refusal)
                : throw new InvalidOperationException("The action failed.");

        // Act
        var run = StartAsync(cut, ThrowsOnSecondRun);
        await WaitForCodeFormAsync(cut);
        Type(cut, "123456");
        await Should.ThrowAsync<InvalidOperationException>(() => SubmitAsync(cut));
        var result = await run;

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.IsRecentCodeRequired.ShouldBeTrue();
        cut.FindAll("#two-factor-code").ShouldBeEmpty();
    }
}
