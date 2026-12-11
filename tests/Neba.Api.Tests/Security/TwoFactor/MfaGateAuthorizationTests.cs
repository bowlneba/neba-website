using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;

using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
public sealed class MfaGateAuthorizationTests : IAsyncLifetime
{
    private static readonly Uri GatedUri = new(MfaGatedEndpoint.Route, UriKind.Relative);

    // Whole seconds, as the token's claim holds them, so "exactly 15 minutes" is exact.
    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

    private MfaGateApiHost _host = null!;

    public async ValueTask InitializeAsync()
        => _host = await MfaGateApiHost.StartAsync(_timeProvider);

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    private async Task<HttpStatusCode> GetStatusAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, GatedUri);

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _host.Client.SendAsync(request, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    [Fact(DisplayName = "The gate should answer 401 without a token")]
    public async Task Gate_ShouldReturn401_WhenThereIsNoToken()
    {
        // Arrange
        const string? token = null;

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "The gate should answer 403 for the permission without a two-factor session")]
    public async Task Gate_ShouldReturn403_WhenSessionUsedAPasswordOnly()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.PasswordOnly);

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The gate should answer 403 for a two-factor session without the permission")]
    public async Task Gate_ShouldReturn403_WhenPermissionIsMissing()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(authenticationMethods: AuthenticationMethods.TwoFactor);

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The gate should let through the permission with a two-factor session, without reading the database")]
    public async Task Gate_ShouldAllow_WhenPermissionAndTwoFactorsArePresent()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow());

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.NoContent);
    }

    [Theory(DisplayName = "The gate should accept a code from 14 or 15 minutes ago and refuse one from 16")]
    [InlineData(14, HttpStatusCode.NoContent, TestDisplayName = "14 minutes")]
    [InlineData(15, HttpStatusCode.NoContent, TestDisplayName = "15 minutes")]
    [InlineData(16, HttpStatusCode.Forbidden, TestDisplayName = "16 minutes")]
    public async Task Gate_ShouldJudgeTheAgeOfTheCode(int minutesOld, HttpStatusCode expected)
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow().AddMinutes(-minutesOld));

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(expected);
    }

    [Fact(DisplayName = "The gate should answer 403 for a two-factor session with the permission but no time of the last code")]
    public async Task Gate_ShouldReturn403_WhenThereIsNoCodeTime()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor);

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The gate should answer 403 for a code time in the future")]
    public async Task Gate_ShouldReturn403_WhenTheCodeTimeIsInTheFuture()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow().AddMinutes(5));

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<HttpStatusCode> GetStatusWithCookieAsync(Uri uri)
    {
        var cookie = _host.CreateWebsiteCookie(
            new Claim(Permissions.ClaimType, MfaGatedEndpoint.Permission.Value),
            new Claim(AuthenticationMethods.ClaimType, AuthenticationMethods.MultiFactor));
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Add("Cookie", cookie);

        using var response = await _host.Client.SendAsync(request, TestContext.Current.CancellationToken);

        return response.StatusCode;
    }

    [Fact(DisplayName = "An API route should refuse a request that carries only the website cookie")]
    public async Task ApiRoute_ShouldReturn401_WhenOnlyTheWebsiteCookieIsSent()
    {
        // Arrange
        var uri = GatedUri;

        // Act
        var status = await GetStatusWithCookieAsync(uri);

        // Assert
        status.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "The background jobs dashboard should still accept the website cookie")]
    public async Task Dashboard_ShouldAcceptTheWebsiteCookie()
    {
        // Arrange
        var uri = new Uri(MfaGateApiHost.DashboardPath, UriKind.Relative);

        // Act
        var status = await GetStatusWithCookieAsync(uri);

        // Assert
        status.ShouldBe(HttpStatusCode.NoContent);
    }
}