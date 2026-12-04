using Bogus;

using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class TwoFactorSetupDtoFactory
{
    public const string ValidSharedKey = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";
    public static readonly Uri ValidAuthenticatorUri = new("otpauth://totp/BowlNEBA:test%40bowlneba.com?secret=JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP&issuer=BowlNEBA&digits=6");

    internal static TwoFactorSetupDto Create(
        string? sharedKey = null,
        Uri? authenticatorUri = null)
        => new()
        {
            SharedKey = sharedKey ?? ValidSharedKey,
            AuthenticatorUri = authenticatorUri ?? ValidAuthenticatorUri,
        };

    internal static IReadOnlyCollection<TwoFactorSetupDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TwoFactorSetupDto
        {
            SharedKey = faker.Random.String2(32, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"),
            AuthenticatorUri = new Uri($"otpauth://totp/BowlNEBA:{Uri.EscapeDataString(faker.Internet.Email())}?secret={faker.Random.String2(32, "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567")}&issuer=BowlNEBA&digits=6"),
        })];
    }

    internal static IReadOnlyCollection<TwoFactorSetupDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}