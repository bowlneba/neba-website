using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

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

    // A token, and a stored session record that agrees with it.
    private string CreateToken(
        IReadOnlyCollection<Permissions>? permissions = null,
        IReadOnlyCollection<string>? authenticationMethods = null,
        DateTimeOffset? twoFactorCodeAcceptedAt = null)
    {
        _host.Sessions.Record = StoredRefreshTokenFactory.Create(
            authenticationMethods: [.. authenticationMethods ?? []],
            twoFactorCodeAcceptedAt: twoFactorCodeAcceptedAt);

        return TestAccessTokenFactory.Create(
            permissions: permissions,
            authenticationMethods: authenticationMethods,
            twoFactorCodeAcceptedAt: twoFactorCodeAcceptedAt);
    }

    private async Task<HttpStatusCode> GetStatusAsync(string? token)
        => (await GetAsync(token)).Status;

    // The problem code a 403 carries, or null when the body has none.
    private async Task<(HttpStatusCode Status, string? ProblemCode)> GetAsync(string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, GatedUri);

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _host.Client.SendAsync(request, TestContext.Current.CancellationToken);
        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;

        if (content.Length > 0 && response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.Ordinal) == true)
        {
            using var document = JsonDocument.Parse(content);
            code = document.RootElement.TryGetProperty("code", out var property) ? property.GetString() : null;
        }

        return (response.StatusCode, code);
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
        var token = CreateToken(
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
        var token = CreateToken(authenticationMethods: AuthenticationMethods.TwoFactor);

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The gate should let through the permission with a two-factor session and a matching stored session")]
    public async Task Gate_ShouldAllow_WhenPermissionAndTwoFactorsArePresent()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow());

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "The gate should answer a stale code with 403 and the recent-code problem code")]
    public async Task Gate_ShouldReturnTheProblemCode_WhenTheCodeIsStale()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow().AddMinutes(-16));

        // Act
        var (status, code) = await GetAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
        code.ShouldBe(AuthenticationMethods.RecentCodeRequiredProblemCode);
    }

    [Fact(DisplayName = "The gate should answer a missing code time with 403 and the recent-code problem code")]
    public async Task Gate_ShouldReturnTheProblemCode_WhenThereIsNoCodeTime()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor);

        // Act
        var (status, code) = await GetAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
        code.ShouldBe(AuthenticationMethods.RecentCodeRequiredProblemCode);
    }

    [Fact(DisplayName = "The gate should answer a password-only session that holds the permission with the problem code")]
    public async Task Gate_ShouldReturnTheProblemCode_WhenTheSessionIsPasswordOnly()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.PasswordOnly);

        // Act
        var (status, code) = await GetAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
        code.ShouldBe(AuthenticationMethods.RecentCodeRequiredProblemCode);
    }

    [Fact(DisplayName = "The gate should give a caller without the permission a plain 403 with no problem code, even with a stale code")]
    public async Task Gate_ShouldGiveNoProblemCode_WhenThePermissionIsMissing()
    {
        // Arrange
        var token = CreateToken(
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow().AddMinutes(-16));

        // Act
        var (status, code) = await GetAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
        code.ShouldBeNull();
    }

    [Theory(DisplayName = "The gate should accept a code from 14 or 15 minutes ago and refuse one from 16")]
    [InlineData(14, HttpStatusCode.NoContent, TestDisplayName = "14 minutes")]
    [InlineData(15, HttpStatusCode.NoContent, TestDisplayName = "15 minutes")]
    [InlineData(16, HttpStatusCode.Forbidden, TestDisplayName = "16 minutes")]
    public async Task Gate_ShouldJudgeTheAgeOfTheCode(int minutesOld, HttpStatusCode expected)
    {
        // Arrange
        var token = CreateToken(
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
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor);

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The gate should accept a code time a few seconds ahead of the API's clock")]
    public async Task Gate_ShouldAllow_WhenTheCodeTimeIsWithinTheClockSkew()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow().AddSeconds(10));

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "The gate should refuse a token whose session was reset to password only after it was issued")]
    public async Task Gate_ShouldReturnTheProblemCode_WhenTheStoredSessionLostTwoFactor()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow());
        _host.Sessions.Record = StoredRefreshTokenFactory.Create(authenticationMethods: AuthenticationMethods.PasswordOnly);

        // Act
        var (status, code) = await GetAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
        code.ShouldBe(AuthenticationMethods.RecentCodeRequiredProblemCode);
    }

    [Fact(DisplayName = "The gate should refuse a token whose session was removed after it was issued")]
    public async Task Gate_ShouldReturn403_WhenTheStoredSessionIsGone()
    {
        // Arrange
        var token = CreateToken(
            permissions: [MfaGatedEndpoint.Permission],
            authenticationMethods: AuthenticationMethods.TwoFactor,
            twoFactorCodeAcceptedAt: _timeProvider.GetUtcNow());
        _host.Sessions.Record = null;

        // Act
        var status = await GetStatusAsync(token);

        // Assert
        status.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "The gate should answer 403 for a code time in the future")]
    public async Task Gate_ShouldReturn403_WhenTheCodeTimeIsInTheFuture()
    {
        // Arrange
        var token = CreateToken(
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