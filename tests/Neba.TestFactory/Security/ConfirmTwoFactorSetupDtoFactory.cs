using Bogus;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class ConfirmTwoFactorSetupDtoFactory
{
    public const string ValidEmail = LoginResponseFactory.ValidEmail;

    internal static ConfirmTwoFactorSetupDto Create(
        IReadOnlyCollection<string>? recoveryCodes = null,
        TokenPair? tokens = null,
        Ulid? userId = null,
        string? email = null)
        => new()
        {
            RecoveryCodes = recoveryCodes ?? ["ABCDE-FGHJK", "MNPQR-TVWXY"],
            Tokens = tokens ?? TokenPairFactory.Create(),
            UserId = userId ?? Ulid.NewUlid(),
            Email = email ?? ValidEmail,
        };

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ConfirmTwoFactorSetupDto
        {
            RecoveryCodes = [.. faker.Make(10, () => faker.Random.Replace("?????-?????"))],
            Tokens = TokenPairFactory.Bogus(1, faker).Single(),
            UserId = Ulid.Bogus(faker),
            Email = faker.Internet.Email(),
        })];
    }

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}