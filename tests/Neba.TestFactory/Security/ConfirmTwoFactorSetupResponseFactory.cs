using Bogus;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class ConfirmTwoFactorSetupResponseFactory
{
    public const string ValidAccessToken = LoginResponseFactory.ValidAccessToken;
    public const string ValidRefreshToken = LoginResponseFactory.ValidRefreshToken;
    public static readonly DateTimeOffset ValidExpiresAt = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public const string ValidUserId = LoginResponseFactory.ValidUserId;
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    public static ConfirmTwoFactorSetupResponse Create(
        IReadOnlyCollection<string>? recoveryCodes = null,
        string? accessToken = null,
        string? refreshToken = null,
        DateTimeOffset? expiresAt = null,
        string? userId = null,
        string? email = null)
        => new()
        {
            RecoveryCodes = recoveryCodes ?? ["ABCDE-FGHJK", "MNPQR-TVWXY"],
            AccessToken = accessToken ?? ValidAccessToken,
            RefreshToken = refreshToken ?? ValidRefreshToken,
            ExpiresAt = expiresAt ?? ValidExpiresAt,
            UserId = userId ?? ValidUserId,
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ConfirmTwoFactorSetupResponse
        {
            RecoveryCodes = [.. faker.Make(10, () => faker.Random.Replace("?????-?????"))],
            AccessToken = faker.Random.AlphaNumeric(256),
            RefreshToken = faker.Random.AlphaNumeric(64),
            ExpiresAt = faker.Date.FutureOffset(),
            UserId = Ulid.BogusString(faker),
            Email = faker.Internet.Email(),
        })];
    }

    public static IReadOnlyCollection<ConfirmTwoFactorSetupResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}