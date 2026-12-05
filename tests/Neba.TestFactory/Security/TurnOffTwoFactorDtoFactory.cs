using Bogus;

using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

namespace Neba.TestFactory.Security;

public static class TurnOffTwoFactorDtoFactory
{
    internal static TurnOffTwoFactorDto Create(
        NewSession? session = null)
        => new()
        {
            Session = session ?? NewSessionFactory.Create(),
        };

    /// <summary>The result when two-factor sign-in was already off: no new session.</summary>
    internal static TurnOffTwoFactorDto CreateAlreadyOff()
        => new() { Session = null };

    internal static IReadOnlyCollection<TurnOffTwoFactorDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => new TurnOffTwoFactorDto
        {
            Session = NewSessionFactory.Bogus(1, faker).Single(),
        })];
    }

    internal static IReadOnlyCollection<TurnOffTwoFactorDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}