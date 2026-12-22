using Neba.Api.Kegel;

namespace Neba.TestFactory.Kegel;

public static class KegelCheckResultFactory
{
    internal static KegelCheckResult Create(KegelCheckOutcome? outcome = null, string? kegelName = null)
        => new(outcome ?? KegelCheckOutcome.Matched, kegelName);

    internal static IReadOnlyCollection<KegelCheckResult> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<KegelCheckResult>()
            .CustomInstantiator(f => new(f.PickRandom<KegelCheckOutcome>(), f.Random.Words(2)));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
