using Bogus;

using Neba.Api.Contracts.Security.StartTwoFactorSetup;

namespace Neba.TestFactory.Security;

public static class StartTwoFactorSetupRequestFactory
{
    public const string ValidPassword = LoginRequestFactory.ValidPassword;

    public static StartTwoFactorSetupRequest Create(
        string? password = null)
        => new()
        {
            Setup = new StartTwoFactorSetupInput
            {
                Password = password ?? ValidPassword,
            }
        };

    internal static IReadOnlyCollection<StartTwoFactorSetupRequest> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new StartTwoFactorSetupRequest
        {
            Setup = new StartTwoFactorSetupInput
            {
                Password = faker.Internet.Password(12, false, "\\w", "A1a"),
            }
        })];
    }

    public static IReadOnlyCollection<StartTwoFactorSetupRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}