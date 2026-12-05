using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;
using Neba.Api.Contracts.Security.GetTwoFactorStatus;
using Neba.Api.Contracts.Security.Login;
using Neba.Api.Contracts.Security.RefreshToken;
using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;
using Neba.Api.Contracts.Security.StartTwoFactorSetup;
using Neba.Api.Contracts.Security.TurnOffTwoFactor;
using Neba.Api.Email;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class TwoFactorSelfServiceEndpointIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);

    private SecurityApiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _host = await SecurityApiHost.StartAsync(
            fixture.ConnectionString, services => services.AddSingleton(_emailSender.Object));
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    [Fact(DisplayName = "The status should be refused without a token")]
    public async Task GetStatus_ShouldReturn401_WithoutAToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var response = await _host.Client.GetAsync(new Uri("/security/me/two-factor", UriKind.Relative), ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "The status should answer the token's user and tell caches to keep nothing")]
    public async Task GetStatus_ShouldReturnTheCallersStatus_AndNoStore()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        ApplicationUser user;
        await using (var scope = _host.App.Services.CreateAsyncScope())
        {
            (user, _) = await TwoFactorUserSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "/security/me/two-factor");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestAccessTokenFactory.Create(userId: user.Id));

        // Act
        using var response = await _host.Client.SendAsync(request, ct);
        var status = await response.Content.ReadFromJsonAsync<GetTwoFactorStatusResponse>(ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        status.ShouldBe(GetTwoFactorStatusResponseFactory.Create());
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string accessToken, object body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body, body.GetType()) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return await _host.Client.SendAsync(request, ct);
    }

    private async Task<LoginResponse> LogInAsync(string email, CancellationToken ct)
    {
        using var response = await _host.Client.PostAsJsonAsync(
            "/security/login", LoginRequestFactory.Create(email: email), ct);

        return (await response.Content.ReadFromJsonAsync<LoginResponse>(ct))!;
    }

    [Fact(DisplayName = "Setting up two-factor should end the old session and lead to a two-step sign-in")]
    public async Task Setup_ShouldLeadToATwoStepSignIn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Returns(Task.CompletedTask);
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        await using (var scope = _host.App.Services.CreateAsyncScope())
        {
            (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
                .CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        }

        var before = await LogInAsync(user.Email!, ct);

        // Act
        using var startResponse = await SendAsync(
            HttpMethod.Post, "/security/me/two-factor/authenticator-key", before.AccessToken!,
            StartTwoFactorSetupRequestFactory.Create(), ct);
        var setup = (await startResponse.Content.ReadFromJsonAsync<StartTwoFactorSetupResponse>(ct))!;
        using var confirmResponse = await SendAsync(
            HttpMethod.Put, "/security/me/two-factor", before.AccessToken!,
            ConfirmTwoFactorSetupRequestFactory.Create(AuthenticatorCodeFactory.Create(setup.SharedKey)), ct);
        var confirmed = (await confirmResponse.Content.ReadFromJsonAsync<ConfirmTwoFactorSetupResponse>(ct))!;
        using var oldRefresh = await _host.Client.PostAsJsonAsync(
            "/security/refresh", RefreshTokenRequestFactory.Create(userId: before.UserId, refreshToken: before.RefreshToken), ct);
        var challenge = await LogInAsync(user.Email!, ct);
        using var codeResponse = await _host.Client.PostAsJsonAsync(
            "/security/login/two-factor",
            SignInWithTwoFactorRequestFactory.Create(
                userId: challenge.UserId,
                challenge: challenge.TwoFactorChallenge,
                code: confirmed.RecoveryCodes.First(),
                isRecoveryCode: true),
            ct);

        // Assert
        startResponse.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        confirmResponse.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        confirmed.RecoveryCodes.Count.ShouldBe(10);
        oldRefresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        challenge.TwoFactorChallenge.ShouldNotBeNullOrEmpty();
        codeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact(DisplayName = "New recovery codes should be returned to the signed-in user and not cached")]
    public async Task ReplaceRecoveryCodes_ShouldReturnNewCodes()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Returns(Task.CompletedTask);
        ApplicationUser user;
        TwoFactorEnrollment enrollment;
        await using (var scope = _host.App.Services.CreateAsyncScope())
        {
            (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        }

        // Act
        using var response = await SendAsync(
            HttpMethod.Post, "/security/me/two-factor/recovery-codes",
            TestAccessTokenFactory.Create(userId: user.Id),
            ReplaceRecoveryCodesRequestFactory.Create(code: AuthenticatorCodeFactory.Create(enrollment.SharedKey)), ct);
        var body = await response.Content.ReadFromJsonAsync<ReplaceRecoveryCodesResponse>(ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        body.ShouldNotBeNull().RecoveryCodes.Count.ShouldBe(10);
    }

    [Fact(DisplayName = "Turning two-factor off should take a DELETE with a body, then answer 204 once off")]
    public async Task TurnOff_ShouldBindTheDeleteBody()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Returns(Task.CompletedTask);
        ApplicationUser user;
        TwoFactorEnrollment enrollment;
        await using (var scope = _host.App.Services.CreateAsyncScope())
        {
            (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(
                scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
        }

        var accessToken = TestAccessTokenFactory.Create(userId: user.Id);
        var request = TurnOffTwoFactorRequestFactory.Create(code: AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Act
        using var first = await SendAsync(HttpMethod.Delete, "/security/me/two-factor", accessToken, request, ct);
        var body = await first.Content.ReadFromJsonAsync<TurnOffTwoFactorResponse>(ct);
        using var second = await SendAsync(HttpMethod.Delete, "/security/me/two-factor", accessToken, request, ct);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        first.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        body.ShouldNotBeNull().AccessToken.ShouldNotBeNullOrEmpty();
        second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Theory(DisplayName = "Every change to two-factor sign-in should be refused without a token")]
    [InlineData("POST", "/security/me/two-factor/authenticator-key", TestDisplayName = "Start setup")]
    [InlineData("PUT", "/security/me/two-factor", TestDisplayName = "Confirm setup")]
    [InlineData("POST", "/security/me/two-factor/recovery-codes", TestDisplayName = "New codes")]
    [InlineData("DELETE", "/security/me/two-factor", TestDisplayName = "Turn off")]
    public async Task Change_ShouldReturn401_WithoutAToken(string method, string path)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };

        // Act
        using var response = await _host.Client.SendAsync(request, ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "Every change to two-factor sign-in should answer 400 naming a missing field")]
    [InlineData("POST", "/security/me/two-factor/authenticator-key", "{\"setup\":{\"password\":\"\"}}", "setup.password", TestDisplayName = "Start setup")]
    [InlineData("PUT", "/security/me/two-factor", "{\"confirmation\":{\"code\":\"\"}}", "confirmation.code", TestDisplayName = "Confirm setup")]
    [InlineData("POST", "/security/me/two-factor/recovery-codes", "{\"proof\":{\"password\":\"x\",\"code\":\"\",\"isRecoveryCode\":false}}", "proof.code", TestDisplayName = "New codes")]
    [InlineData("DELETE", "/security/me/two-factor", "{\"proof\":{\"password\":\"\",\"code\":\"123456\",\"isRecoveryCode\":false}}", "proof.password", TestDisplayName = "Turn off")]
    public async Task Change_ShouldReturn400_WhenAFieldIsMissing(string method, string path, string json, string field)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestAccessTokenFactory.Create());

        // Act
        using var response = await _host.Client.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        body.ShouldContain(field);
    }
}
