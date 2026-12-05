using Bogus;

using Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class ConfirmTwoFactorSetupRequestFactory
{
    public const string ValidCode = "123456";

    public static ConfirmTwoFactorSetupRequest Create(
        string? code = null)
        => new()
        {
            Confirmation = new ConfirmTwoFactorSetupInput
            {
                Code = code ?? ValidCode,
            }
        };

    internal static IReadOnlyCollection<ConfirmTwoFactorSetupRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new ConfirmTwoFactorSetupRequest
        {
            Confirmation = new ConfirmTwoFactorSetupInput
            {
                Code = faker.Random.ReplaceNumbers("######"),
            }
        })];
    }

    public static IReadOnlyCollection<ConfirmTwoFactorSetupRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}