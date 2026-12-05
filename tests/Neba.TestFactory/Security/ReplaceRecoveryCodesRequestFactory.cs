using Bogus;

using Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

namespace Neba.TestFactory.Security;

public static class ReplaceRecoveryCodesRequestFactory
{
    public const string ValidPassword = LoginRequestFactory.ValidPassword;
    public const string ValidCode = "123456";
    public const bool ValidIsRecoveryCode = false;

    public static ReplaceRecoveryCodesRequest Create(
        string? password = null,
        string? code = null,
        bool? isRecoveryCode = null)
        => new()
        {
            Proof = new ReplaceRecoveryCodesInput
            {
                Password = password ?? ValidPassword,
                Code = code ?? ValidCode,
                IsRecoveryCode = isRecoveryCode ?? ValidIsRecoveryCode,
            }
        };

    internal static IReadOnlyCollection<ReplaceRecoveryCodesRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ReplaceRecoveryCodesRequest
        {
            Proof = new ReplaceRecoveryCodesInput
            {
                Password = faker.Internet.Password(12, false, "\\w", "A1a"),
                Code = faker.Random.ReplaceNumbers("######"),
                IsRecoveryCode = faker.Random.Bool(),
            }
        })];
    }

    public static IReadOnlyCollection<ReplaceRecoveryCodesRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}