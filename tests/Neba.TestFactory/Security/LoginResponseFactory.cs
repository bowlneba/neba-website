using Bogus;

using Neba.Api.Contracts.Security.Login;

namespace Neba.TestFactory.Security;

public static class LoginResponseFactory
{
    public const string ValidAccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.test-access-token";
    public const string ValidRefreshToken = "test-refresh-token-value";
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = "01000000000000000000000001";
    public const string ValidEmail = "test@bowlneba.com";
    public const string ValidTwoFactorChallenge = "test-two-factor-challenge";

    public static LoginResponse Create(
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };

    /// <summary>The password step's response for a user with two-factor sign-in: no tokens, no email.</summary>
    public static LoginResponse CreateChallenge(
        string? userId = null,
        string? twoFactorChallenge = null)
        => new()
        {
            UserId = userId ?? ValidUserId,
            TwoFactorChallenge = twoFactorChallenge ?? ValidTwoFactorChallenge,
        };

    internal static IReadOnlyCollection<LoginResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new LoginResponse
        {
            AccessToken = faker.Random.AlphaNumeric(256),
            RefreshToken = faker.Random.AlphaNumeric(64),
            ExpiresAt = faker.Date.FutureOffset(),
            UserId = Ulid.BogusString(faker),
            Email = faker.Internet.Email(),
        })];
    }

    public static IReadOnlyCollection<LoginResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}