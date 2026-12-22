using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Kegel;

namespace Neba.TestFactory.Kegel;

public static class KegelWarningFactory
{
    public const string ValidKegelName = "Dead Man's Curve V2";

    public static KegelWarning Create(string? code = null, string? kegelName = null)
        => new(code ?? OilPatternKegelWarningCodes.NameMismatch, kegelName ?? ValidKegelName);

    public static IReadOnlyCollection<KegelWarning> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<KegelWarning>()
            .CustomInstantiator(f => new(OilPatternKegelWarningCodes.NameMismatch, f.Random.Words(2)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
