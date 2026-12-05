using Bogus;

using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

namespace Neba.TestFactory.Security;

public static class TwoFactorStatusDtoFactory
{
    public const bool ValidIsEnabled = true;
    public const int ValidRecoveryCodesRemaining = 10;

    internal static TwoFactorStatusDto Create(
        bool? isEnabled = null,
        int? recoveryCodesRemaining = null)
        => new()
        {
            IsEnabled = isEnabled ?? ValidIsEnabled,
            RecoveryCodesRemaining = recoveryCodesRemaining ?? ValidRecoveryCodesRemaining,
        };

    /// <summary>The status of a user with two-factor sign-in off.</summary>
    internal static TwoFactorStatusDto CreateOff()
        => Create(isEnabled: false, recoveryCodesRemaining: 0);

    internal static IReadOnlyCollection<TwoFactorStatusDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            // No codes are counted while two-factor sign-in is off.
            var isEnabled = faker.Random.Bool();

            return new TwoFactorStatusDto
            {
                IsEnabled = isEnabled,
                RecoveryCodesRemaining = isEnabled ? faker.Random.Int(0, 10) : 0,
            };
        })];
    }

    internal static IReadOnlyCollection<TwoFactorStatusDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}