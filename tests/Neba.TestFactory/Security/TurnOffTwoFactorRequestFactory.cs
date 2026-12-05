using Bogus;

using Neba.Api.Contracts.Security.TurnOffTwoFactor;

namespace Neba.TestFactory.Security;

public static class TurnOffTwoFactorRequestFactory
{
    public const string ValidPassword = LoginRequestFactory.ValidPassword;
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static TurnOffTwoFactorRequest Create(
        string? password = null,
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            Proof = new TurnOffTwoFactorInput
            {
                Password = password ?? ValidPassword,
                Code = code ?? ValidCode,
                IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
            }
        };

    internal static IReadOnlyCollection<TurnOffTwoFactorRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TurnOffTwoFactorRequest
        {
            Proof = new TurnOffTwoFactorInput
            {
                Password = faker.Internet.Password(12, false, "\\w", "A1a"),
                Code = faker.Random.ReplaceNumbers("######"),
                IsRecoveryCode = faker.Random.Bool(),
            }
        })];
    }

    public static IReadOnlyCollection<TurnOffTwoFactorRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}