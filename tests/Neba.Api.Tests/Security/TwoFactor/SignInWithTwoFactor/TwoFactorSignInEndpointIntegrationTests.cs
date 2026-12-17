using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Login;
using Neba.Api.Contracts.Security.RefreshToken;
using Neba.Api.Contracts.Security.SignInWithTwoFactor;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.SignInWithTwoFactor;

[IntegrationTest]
[Component("Security")]
public sealed class TwoFactorSignInEndpointIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private SecurityApiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _host = await SecurityApiHost.StartAsync(fixture.ConnectionString);
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    private async Task<(ApplicationUser User, TwoFactorEnrollment Enrollment)> SeedAsync()
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        return await TwoFactorUserSeeder.SeedAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
    }

    private static IEnumerable<string> MethodsOf(string accessToken)
        => new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value);

    [Fact(DisplayName = "Login, the code step and a refresh should give a two-factor session that no cache keeps")]
    public async Task SignIn_ShouldGiveATwoFactorSession_ThatSurvivesRefresh()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (user, enrollment) = await SeedAsync();

        // Act
        using var loginResponse = await _host.Client.PostAsJsonAsync(
            "/security/login", new { email = user.Email, password = LoginRequestFactory.ValidPassword }, ct);
        var login = (await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(ct))!;
        using var codeResponse = await _host.Client.PostAsJsonAsync(
            "/security/login/two-factor",
            SignInWithTwoFactorRequestFactory.Create(
                userId: login.UserId,
                challenge: login.TwoFactorChallenge,
                code: AuthenticatorCodeFactory.Create(enrollment.SharedKey)),
            ct);
        var session = (await codeResponse.Content.ReadFromJsonAsync<SignInWithTwoFactorResponse>(ct))!;
        using var refreshResponse = await _host.Client.PostAsJsonAsync(
            "/security/refresh",
            RefreshTokenRequestFactory.Create(userId: session.UserId, refreshToken: session.RefreshToken),
            ct);
        var refreshed = (await refreshResponse.Content.ReadFromJsonAsync<RefreshTokenResponse>(ct))!;

        // Assert
        login.AccessToken.ShouldBeNull();
        login.RefreshToken.ShouldBeNull();
        loginResponse.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        codeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        codeResponse.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        MethodsOf(session.AccessToken).ShouldBe(AuthenticationMethods.TwoFactor);
        MethodsOf(refreshed.AccessToken).ShouldBe(AuthenticationMethods.TwoFactor);
    }

    [Fact(DisplayName = "The code step should answer 400 naming a missing field")]
    public async Task SignInWithTwoFactor_ShouldReturn400_WhenTheCodeIsMissing()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var response = await _host.Client.PostAsJsonAsync(
            "/security/login/two-factor", SignInWithTwoFactorRequestFactory.Create(code: string.Empty), ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var problem = JsonDocument.Parse(body);
        var error = problem.RootElement.GetProperty("errors").EnumerateArray().ShouldHaveSingleItem();
        // Test hosts turn off FluentValidation camel-casing for the whole process, so only the casing differs from production.
        error.GetProperty("name").GetString().ShouldBe("signIn.code", StringCompareShould.IgnoreCase);
        error.GetProperty("reason").GetString().ShouldBe("Code is required.");
    }
}