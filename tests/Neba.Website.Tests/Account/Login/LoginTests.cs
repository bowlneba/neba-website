using System.Net;
using System.Security.Claims;

using Bunit;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Login;
using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;
using Neba.Website.Server.Account;
using Neba.Website.Server.Account.Login;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.Account.Login;

[UnitTest]
[Component("Website.Account.Login")]
public sealed class LoginTests : IDisposable
{
    private readonly BunitContext _ctx;
    private readonly Mock<ISecurityApi> _mockApi;
    private readonly Mock<IAuthenticationService> _authServiceMock;

    public LoginTests()
    {
        _mockApi = new Mock<ISecurityApi>(MockBehavior.Strict);
        _authServiceMock = new Mock<IAuthenticationService>(MockBehavior.Strict);

        _ctx = new BunitContext();
        _ctx.Services.AddSingleton(_mockApi.Object);
        _ctx.Services.AddSingleton(new AdminLoginSettings());
        _ctx.Services.AddSingleton(NullLogger<Neba.Website.Server.Account.Login.Login>.Instance);
        _ctx.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private readonly StubApiResponse<LoginResponse> _challengeResponse = new()
    {
        IsSuccessStatusCode = true,
        Content = LoginResponseFactory.CreateChallenge()
    };

    public void Dispose()
    {
        _challengeResponse.Dispose();
        _ctx.Dispose();
    }

    [Fact(DisplayName = "Should render the email and password fields")]
    public void Render_ShouldRenderEmailAndPasswordFields()
    {
        // Arrange & Act
        var cut = RenderLogin();

        // Assert
        cut.Find("#email").ShouldNotBeNull();
        cut.Find("#password").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should show validation messages when submitting an empty form")]
    public void Submit_ShouldShowValidationMessages_WhenFormIsEmpty()
    {
        // Arrange
        var cut = RenderLogin();

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Markup.ShouldContain("Email is required.");
        cut.Markup.ShouldContain("Password is required.");
    }

    [Fact(DisplayName = "Should show an error message when credentials are invalid")]
    public void Submit_ShouldShowErrorMessage_WhenCredentialsAreInvalid()
    {
        // Arrange
        using var response = new StubApiResponse<LoginResponse>
        {
            IsSuccessStatusCode = false,
            Content = (LoginResponse?)null
        };

        _mockApi
            .Setup(x => x.LoginAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var cut = RenderLogin();
        FillForm(cut, "bowler@bowlneba.com", "WrongPassword1");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Markup.ShouldContain("Invalid email or password.");
    }

    [Fact(DisplayName = "Should show a generic error message when the API call throws")]
    public void Submit_ShouldShowGenericErrorMessage_WhenApiCallThrows()
    {
        // Arrange
        _mockApi
            .Setup(x => x.LoginAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("network down"));

        var cut = RenderLogin();
        FillForm(cut, "bowler@bowlneba.com", "Password123");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Markup.ShouldContain("Unable to reach the server.");
    }

    [Fact(DisplayName = "Should sign in and navigate home when credentials are valid")]
    public void Submit_ShouldSignInAndNavigateHome_WhenCredentialsAreValid()
    {
        // Arrange
        var loginResponse = LoginResponseFactory.Create(
            accessToken: BuildJwt(),
            refreshToken: "refresh-token",
            expiresAt: DateTimeOffset.UtcNow.AddMinutes(15),
            userId: "user-1",
            email: "bowler@bowlneba.com");

        using var response = new StubApiResponse<LoginResponse>
        {
            IsSuccessStatusCode = true,
            Content = loginResponse
        };

        _mockApi
            .Setup(x => x.LoginAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _authServiceMock
            .Setup(s => s.SignInAsync(
                It.IsAny<HttpContext>(),
                Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
                It.Is<ClaimsPrincipal>(p => p.FindFirst(ClaimTypes.NameIdentifier)!.Value == "user-1"),
                It.IsAny<AuthenticationProperties>()))
            .Returns(Task.CompletedTask)
            .Verifiable();

        var cut = RenderLogin();
        FillForm(cut, "bowler@bowlneba.com", "Password123");

        // Act
        cut.Find("form").Submit();

        // Assert
        _authServiceMock.VerifyAll();
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.Uri.ShouldEndWith("/");
    }

    [Fact(DisplayName = "A challenge should show the code step and sign nobody in")]
    public void Submit_ShouldShowCodeStep_WhenAChallengeComesBack()
    {
        // Arrange
        SetUpChallenge();
        var cut = RenderLogin();
        FillForm(cut, "bowler@bowlneba.com", "Password123");
        var startedAt = _ctx.Services.GetRequiredService<NavigationManager>().Uri;

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Enter your code");
        cut.Find("input[type=hidden][name='_codeForm.UserId']").GetAttribute("value").ShouldBe(LoginResponseFactory.ValidUserId);
        cut.Find("input[type=hidden][name='_codeForm.Challenge']").GetAttribute("value").ShouldBe(LoginResponseFactory.ValidTwoFactorChallenge);
        cut.Find("input[type=hidden][name='_codeForm.IsRecoveryCode']").GetAttribute("value").ShouldBe("false");
        cut.Find("form").HasAttribute("action").ShouldBeFalse();
        cut.FindAll("#password").ShouldBeEmpty();
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldBe(startedAt);
    }

    [Fact(DisplayName = "The page should have no render mode, so signing in can write the cookie")]
    public void Page_ShouldHaveNoRenderMode()
    {
        // Arrange
        var page = typeof(Neba.Website.Server.Account.Login.Login);

        // Act
        var renderModes = page.GetCustomAttributes(typeof(RenderModeAttribute), inherit: true);

        // Assert
        renderModes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The code field should ask the browser for a one-time code")]
    public void CodeStep_ShouldDescribeTheAppCodeField()
    {
        // Arrange
        var cut = RenderCodeStep();

        // Act
        var input = cut.Find("#code");

        // Assert
        input.GetAttribute("autocomplete").ShouldBe("one-time-code");
        input.GetAttribute("inputmode").ShouldBe("numeric");
        input.GetAttribute("maxlength").ShouldBe("32");
        cut.Find("a.login-cancel").GetAttribute("href").ShouldBe("/");
        cut.Find("a.login-cancel").GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Switching to a recovery code should call nothing and change the field")]
    public void Submit_ShouldSwitchToRecoveryCode_WithoutACall()
    {
        // Arrange
        var cut = RenderCodeStep();

        // Act
        SwitchToRecoveryCode(cut);

        // Assert
        var input = cut.Find("#code");
        input.GetAttribute("autocomplete").ShouldBe("off");
        input.GetAttribute("autocapitalize").ShouldBe("characters");
        input.GetAttribute("spellcheck").ShouldBe("false");
        input.HasAttribute("inputmode").ShouldBeFalse();
        cut.Markup.ShouldNotContain("Unable to reach the server.");
    }

    [Fact(DisplayName = "An empty code should be refused beside the field without a call")]
    public void Submit_ShouldRefuseAnEmptyCode_WithoutACall()
    {
        // Arrange
        var cut = RenderCodeStep();

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("#code-error").TextContent.ShouldBe("Enter the code your app shows now.");
        cut.Find("#code").GetAttribute("aria-describedby").ShouldBe("code-error");
        cut.Markup.ShouldNotContain("Unable to reach the server.");
    }

    [Theory(DisplayName = "A good code should sign in with how the person proved it, and go only to a safe address")]
    [InlineData("?ReturnUrl=%2Ftournaments", "/tournaments", TestDisplayName = "A local address")]
    [InlineData("?ReturnUrl=https%3A%2F%2Fexample.com%2F", "/", TestDisplayName = "Another site")]
    public void Submit_ShouldSignIn_WhenCodeIsAccepted(string queryString, string expectedPath)
    {
        // Arrange
        var content = SignInWithTwoFactorResponseFactory.Create(accessToken: BuildJwt("""{"sub":"user-1","amr":["pwd","otp","mfa"]}"""), userId: "user-1");
        using var response = new StubApiResponse<SignInWithTwoFactorResponse> { IsSuccessStatusCode = true, Content = content };
        SignInWithTwoFactorRequest? sent = null;
        _mockApi
            .Setup(x => x.SignInWithTwoFactorAsync(It.IsAny<SignInWithTwoFactorRequest>(), It.IsAny<CancellationToken>()))
            .Callback<SignInWithTwoFactorRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(response);
        ClaimsPrincipal? signedIn = null;
        _authServiceMock
            .Setup(s => s.SignInAsync(
                It.IsAny<HttpContext>(),
                Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string, ClaimsPrincipal, AuthenticationProperties>((_, _, principal, _) => signedIn = principal)
            .Returns(Task.CompletedTask);
        var cut = RenderCodeStep(queryString);
        cut.Find("#code").Change("123456");

        // Act
        cut.Find("form").Submit();

        // Assert
        var request = sent.ShouldNotBeNull();
        request.SignIn.UserId.ShouldBe(LoginResponseFactory.ValidUserId);
        request.SignIn.Challenge.ShouldBe(LoginResponseFactory.ValidTwoFactorChallenge);
        request.SignIn.Code.ShouldBe("123456");
        request.SignIn.IsRecoveryCode.ShouldBeFalse();
        signedIn.ShouldNotBeNull().FindAll("amr").Select(claim => claim.Value).ShouldBe(["pwd", "otp", "mfa"]);
        new Uri(_ctx.Services.GetRequiredService<NavigationManager>().Uri).AbsolutePath.ShouldBe(expectedPath);
    }

    [Theory(DisplayName = "A refusal that leaves the person on the code step should say why and clear the code")]
    [InlineData(HttpStatusCode.UnprocessableEntity, "That code is incorrect or has already been used.", TestDisplayName = "422")]
    [InlineData(HttpStatusCode.TooManyRequests, "Too many attempts. Wait a few minutes. You may need to enter your password again.", TestDisplayName = "429")]
    [InlineData(HttpStatusCode.InternalServerError, "We couldn't check app codes right now. Try again, or use a recovery code.", TestDisplayName = "500")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Something went wrong. Please try again.", TestDisplayName = "503")]
    public void Submit_ShouldStayOnCodeStep_WhenRefused(HttpStatusCode status, string message)
    {
        // Arrange
        using var response = new StubApiResponse<SignInWithTwoFactorResponse> { IsSuccessStatusCode = false, StatusCode = status };
        SetUpCodeAnswer(response);
        var cut = RenderCodeStep();
        cut.Find("#code").Change("123456");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain(message);
        cut.Find("h1").TextContent.ShouldBe("Enter your code");
        cut.Find("#code").GetAttribute("value").ShouldBeNullOrEmpty();
    }

    [Theory(DisplayName = "A refusal that ends the sign-in should go back to the password step")]
    [InlineData(HttpStatusCode.Unauthorized, "Your sign-in has expired. Enter your email and password again.", TestDisplayName = "401")]
    [InlineData(HttpStatusCode.Conflict, "Your account is locked after too many failed attempts. Try again in a few minutes.", TestDisplayName = "409")]
    public void Submit_ShouldStartAgain_WhenTheSignInIsOver(HttpStatusCode status, string message)
    {
        // Arrange
        using var response = new StubApiResponse<SignInWithTwoFactorResponse> { IsSuccessStatusCode = false, StatusCode = status };
        SetUpCodeAnswer(response);
        var cut = RenderCodeStep();
        cut.Find("#code").Change("123456");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Markup.ShouldContain(message);
        cut.Find("#password").ShouldNotBeNull();
        cut.FindAll("#code").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A bad request should be reported beside the code")]
    public void Submit_ShouldReportBesideTheField_WhenRequestIsBad()
    {
        // Arrange
        using var response = new StubApiResponse<SignInWithTwoFactorResponse> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.BadRequest };
        SetUpCodeAnswer(response);
        var cut = RenderCodeStep();
        cut.Find("#code").Change("123456");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("#code-error").TextContent.ShouldBe("Check the code and try again.");
    }

    [Fact(DisplayName = "A server failure on a recovery code should not blame the app codes")]
    public void Submit_ShouldShowTheGenericMessage_WhenARecoveryCodeFails()
    {
        // Arrange
        using var response = new StubApiResponse<SignInWithTwoFactorResponse> { IsSuccessStatusCode = false, StatusCode = HttpStatusCode.InternalServerError };
        SetUpCodeAnswer(response);
        var cut = RenderCodeStep();
        SwitchToRecoveryCode(cut);
        cut.Find("#code").Change("ABCDE-FGHJK");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain("Something went wrong. Please try again.");
    }

    [Fact(DisplayName = "Should say the server can't be reached when the code step throws")]
    public void Submit_ShouldShowUnreachableMessage_WhenCodeCallThrows()
    {
        // Arrange
        _mockApi
            .Setup(x => x.SignInWithTwoFactorAsync(It.IsAny<SignInWithTwoFactorRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("network down"));
        var cut = RenderCodeStep();
        cut.Find("#code").Change("123456");

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Markup.ShouldContain("Unable to reach the server.");
    }

    [Theory(DisplayName = "Cancel should be a link, since the page has no circuit to handle a click")]
    [InlineData("", "/", TestDisplayName = "No return address")]
    [InlineData("?ReturnUrl=%2Ftournaments", "/tournaments", TestDisplayName = "A public address")]
    [InlineData("?ReturnUrl=%2Fmanagement", "/", TestDisplayName = "A portal address")]
    public void Render_ShouldLinkCancel_WhenPageHasNoCircuit(string queryString, string expected)
    {
        // Arrange
        // Act
        var cut = RenderLogin(queryString: queryString);

        // Assert
        cut.Find("a.neba-btn-secondary").GetAttribute("href").ShouldBe(expected);
        cut.Find("a.neba-btn-secondary").GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Should show the password-set confirmation when passwordSet=1 is present")]
    public void Render_ShouldShowPasswordSetConfirmation_WhenQueryParameterPresent()
    {
        // Arrange & Act
        var cut = RenderLogin(queryString: "?passwordSet=true");

        // Assert
        cut.Markup.ShouldContain("you can now log in");
    }

    [Fact(DisplayName = "Should not show the password-set confirmation when passwordSet is absent")]
    public void Render_ShouldNotShowPasswordSetConfirmation_WhenQueryParameterAbsent()
    {
        // Arrange & Act
        var cut = RenderLogin();

        // Assert
        cut.Markup.ShouldNotContain("you can now log in");
    }

    [Fact(DisplayName = "Should link to the forgot-password page")]
    public void Render_ShouldShowForgotPasswordLink()
    {
        // Arrange & Act
        var cut = RenderLogin();

        // Assert
        cut.Find("a[href='/account/forgot-password']").TextContent.ShouldBe("Forgot password?");
    }

    [Fact(DisplayName = "A success with neither a challenge nor tokens should sign nobody in")]
    public void Submit_ShouldRefuse_WhenTheAnswerHasNothingToSignInWith()
    {
        // Arrange
        using var response = new StubApiResponse<LoginResponse>
        {
            IsSuccessStatusCode = true,
            Content = LoginResponseFactory.Create() with { AccessToken = null, RefreshToken = null, TwoFactorChallenge = null }
        };
        _mockApi.Setup(x => x.LoginAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(response);
        var cut = RenderLogin();
        FillForm(cut, "bowler@bowlneba.com", "Password123");
        var startedAt = _ctx.Services.GetRequiredService<NavigationManager>().Uri;

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain("Something went wrong. Please try again.");
        cut.Find("#password").ShouldNotBeNull();
        _ctx.Services.GetRequiredService<NavigationManager>().Uri.ShouldBe(startedAt);
    }

    [Fact(DisplayName = "An empty recovery code should ask for a saved code")]
    public void Submit_ShouldAskForASavedCode_WhenTheRecoveryCodeIsEmpty()
    {
        // Arrange
        var cut = RenderCodeStep();
        SwitchToRecoveryCode(cut);

        // Act
        cut.Find("form").Submit();

        // Assert
        cut.Find("#code-error").TextContent.ShouldBe("Enter one of your saved codes.");
    }

    [Fact(DisplayName = "The password-set confirmation should be gone on the code step")]
    public void CodeStep_ShouldHideThePasswordSetConfirmation()
    {
        // Arrange & Act
        var cut = RenderCodeStep("?passwordSet=true");

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Enter your code");
        cut.Markup.ShouldNotContain("you can now log in");
    }

    private void SetUpChallenge()
        => _mockApi
            .Setup(x => x.LoginAsync(It.IsAny<LoginRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_challengeResponse);

    private void SetUpCodeAnswer(StubApiResponse<SignInWithTwoFactorResponse> response)
        => _mockApi
            .Setup(x => x.SignInWithTwoFactorAsync(It.IsAny<SignInWithTwoFactorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

    private IRenderedComponent<Neba.Website.Server.Account.Login.Login> RenderCodeStep(string? queryString = null)
    {
        SetUpChallenge();
        var cut = RenderLogin(queryString);
        FillForm(cut, "bowler@bowlneba.com", "Password123");
        cut.Find("form").Submit();

        return cut;
    }

    // bUnit can't say which of two submit buttons posted, so the value the switch button would post is set here.
    private static void SwitchToRecoveryCode(IRenderedComponent<Neba.Website.Server.Account.Login.Login> cut)
    {
        ((TwoFactorFormModel)cut.FindComponent<EditForm>().Instance.Model!).SwitchTo = "recovery";
        cut.Find("form").Submit();
    }

    private IRenderedComponent<Neba.Website.Server.Account.Login.Login> RenderLogin(string? queryString = null)
    {
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(_authServiceMock.Object).BuildServiceProvider()
        };

        if (queryString is not null)
        {
            var nav = _ctx.Services.GetRequiredService<NavigationManager>();
            nav.NavigateTo("/account/login" + queryString);
        }

        return _ctx.Render<Neba.Website.Server.Account.Login.Login>(p => p.AddCascadingValue(httpContext));
    }

    private static void FillForm(IRenderedComponent<Neba.Website.Server.Account.Login.Login> cut, string email, string password)
    {
        cut.Find("#email").Change(email);
        cut.Find("#password").Change(password);
    }

    private static string BuildJwt(string claims = """{"sub":"user-1"}""")
    {
        var header = Base64UrlEncode("""{"alg":"none","typ":"JWT"}"""u8.ToArray());
        var body = Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(claims));
        return $"{header}.{body}.signature";
    }

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}