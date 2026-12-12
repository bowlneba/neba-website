using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.VerifyTwoFactorCode;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.VerifyTwoFactorCode;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class VerifyTwoFactorCodeEndpointIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string Route = "/security/me/two-factor/verifications";
    private const int PermitLimit = 3;

    private SecurityApiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _host = await SecurityApiHost.StartAsync(
            fixture.ConnectionString,
            settings: new Dictionary<string, string?>
            {
                ["RateLimiting:RecentTwoFactorCodePermitLimit"] = PermitLimit.ToString(CultureInfo.InvariantCulture),
            });
    }

    public async ValueTask DisposeAsync()
        => await _host.StopAsync();

    private async Task<(ApplicationUser User, TwoFactorEnrollment Enrollment)> SeedAsync()
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        return await TwoFactorUserSeeder.SeedAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>());
    }

    private async Task<HttpResponseMessage> PostAsync(string? accessToken, VerifyTwoFactorCodeRequest request)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, Route) { Content = JsonContent.Create(request) };

        if (accessToken is not null)
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await _host.Client.SendAsync(message, TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should return a session whose access token holds the code time, and no-store")]
    public async Task Verify_ShouldReturnTokensWithTheCodeTime()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var before = DateTimeOffset.UtcNow.AddSeconds(-2);
        var (user, enrollment) = await SeedAsync();
        var token = TestAccessTokenFactory.Create(userId: user.Id, authenticationMethods: AuthenticationMethods.PasswordOnly);

        // Act
        using var response = await PostAsync(
            token, VerifyTwoFactorCodeRequestFactory.Create(code: AuthenticatorCodeFactory.Create(enrollment.SharedKey)));
        var body = (await response.Content.ReadFromJsonAsync<VerifyTwoFactorCodeResponse>(ct))!;

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        body.UserId.ShouldBe(user.Id.ToString());
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken).Claims.ToList();
        var codeTime = DateTimeOffset.FromUnixTimeSeconds(long.Parse(
            claims.Single(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType).Value, CultureInfo.InvariantCulture));
        codeTime.ShouldBeInRange(before, DateTimeOffset.UtcNow.AddSeconds(2));
        claims.Where(c => c.Type == AuthenticationMethods.ClaimType).Select(c => c.Value).ShouldBe(AuthenticationMethods.TwoFactor);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should answer 401 without a token")]
    public async Task Verify_ShouldReturn401_WithoutAToken()
    {
        // Arrange
        var request = VerifyTwoFactorCodeRequestFactory.Create();

        // Act
        using var response = await PostAsync(null, request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should answer 409 when two-factor sign-in is off")]
    public async Task Verify_ShouldReturn409_WhenTwoFactorIsOff()
    {
        // Arrange
        await using var scope = _host.App.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await users.CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        var token = TestAccessTokenFactory.Create(userId: user.Id);

        // Act
        using var response = await PostAsync(token, VerifyTwoFactorCodeRequestFactory.Create());

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should answer 422 for a wrong code")]
    public async Task Verify_ShouldReturn422_ForAWrongCode()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var token = TestAccessTokenFactory.Create(userId: user.Id);

        // Act
        using var response = await PostAsync(
            token, VerifyTwoFactorCodeRequestFactory.Create(code: AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey)));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should answer 429 per user once the limit is used up, and name the user not the address")]
    public async Task Verify_ShouldReturn429_PerUser_WhenTheLimitIsExceeded()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var token = TestAccessTokenFactory.Create(userId: user.Id);
        var otherToken = TestAccessTokenFactory.Create(userId: Ulid.NewUlid());
        var wrong = VerifyTwoFactorCodeRequestFactory.Create(code: AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey));
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= PermitLimit; attempt++)
        {
            using var response = await PostAsync(token, wrong);
            statuses.Add(response.StatusCode);
        }

        using var other = await PostAsync(otherToken, wrong);

        // Assert
        statuses.Take(PermitLimit).ShouldAllBe(s => s != HttpStatusCode.TooManyRequests);
        statuses[^1].ShouldBe(HttpStatusCode.TooManyRequests);
        other.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should answer 429 per address for a signed-in caller with no user claim once the limit is used up")]
    public async Task Verify_ShouldReturn429_PerAddress_WhenTheTokenHasNoUser()
    {
        // Arrange
        var token = TestAccessTokenFactory.Create(omitUserId: true);
        var request = VerifyTwoFactorCodeRequestFactory.Create();
        var statuses = new List<HttpStatusCode>();

        // Act
        for (var attempt = 0; attempt <= PermitLimit; attempt++)
        {
            using var response = await PostAsync(token, request);
            statuses.Add(response.StatusCode);
        }

        // Assert
        statuses.Take(PermitLimit).ShouldAllBe(s => s != HttpStatusCode.TooManyRequests);
        statuses[^1].ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact(DisplayName = "POST me/two-factor/verifications should answer 400 naming a missing code")]
    public async Task Verify_ShouldReturn400_WhenTheCodeIsMissing()
    {
        // Arrange
        var (user, _) = await SeedAsync();
        var token = TestAccessTokenFactory.Create(userId: user.Id);

        // Act
        using var response = await PostAsync(token, VerifyTwoFactorCodeRequestFactory.Create(code: string.Empty));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}