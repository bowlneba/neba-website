using Bogus;

using Neba.Api.Security.Login;

namespace Neba.TestFactory.Security;

public static class LoginDtoFactory
{
    public const string ValidAccessToken = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.test-access-token";
    public const string ValidRefreshToken = "test-refresh-token-value";
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidEmail = "test@bowlneba.com";
    public const string ValidTwoFactorChallenge = LoginResponseFactory.ValidTwoFactorChallenge;

    internal static LoginDto Create(
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            Tokens = TokenPairFactory.Create(
                accessToken ?? ValidAccessToken,
                refreshToken ?? ValidRefreshToken,
                expiresAt ?? ValidExpiresAt),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    /// <summary>The password step's result for a user with two-factor sign-in: no tokens, no email.</summary>
    internal static LoginDto CreateChallenge(
        Ulid? userId = null,
        string? twoFactorChallenge = null)
        => new()
        {
            UserId = userId ?? Ulid.NewUlid(),
            TwoFactorChallenge = twoFactorChallenge ?? ValidTwoFactorChallenge,
        };

    internal static IReadOnlyCollection<LoginDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new LoginDto
        {
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<LoginDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}