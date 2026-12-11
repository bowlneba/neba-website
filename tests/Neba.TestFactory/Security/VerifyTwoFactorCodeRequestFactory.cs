using Bogus;

using Neba.Api.Contracts.Security.VerifyTwoFactorCode;

namespace Neba.TestFactory.Security;

public static class VerifyTwoFactorCodeRequestFactory
{
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static VerifyTwoFactorCodeRequest Create(
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            Verification = new VerifyTwoFactorCodeInput
            {
                Code = code ?? ValidCode,
                IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
            }
        };

    internal static IReadOnlyCollection<VerifyTwoFactorCodeRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new VerifyTwoFactorCodeRequest
        {
            Verification = new VerifyTwoFactorCodeInput
            {
                Code = faker.Random.ReplaceNumbers("######"),
                IsRecoveryCode = faker.Random.Bool(),
            }
        })];
    }

    public static IReadOnlyCollection<VerifyTwoFactorCodeRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
