using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundWinnerDefinitionFactory
{
    internal static SidePrizeFundWinnerDefinition Create(
        BowlerId? bowlerId = null, int? place = null, decimal? amount = null, bool isScholarship = false)
        => new(bowlerId ?? BowlerId.New(), place ?? 1, amount ?? 100m, isScholarship);

    internal static IReadOnlyCollection<SidePrizeFundWinnerDefinition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<SidePrizeFundWinnerDefinition>()
            .CustomInstantiator(f => Create(BowlerId.New(), f.IndexFaker + 1, f.Random.Int(1, 20) * 25m));

        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }

        return faker.Generate(count);
    }
}
