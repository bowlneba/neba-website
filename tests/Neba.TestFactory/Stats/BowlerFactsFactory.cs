using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;

namespace Neba.TestFactory.Stats;

internal static class BowlerFactsFactory
{
    public const bool ValidIsWoman = false;
    public static readonly DateOnly ValidDateOfBirth = new(1990, 1, 15);

    public static BowlerFacts Create(
        BowlerId? bowlerId = null,
        bool? isWoman = null,
        DateOnly? dateOfBirth = null)
        => new(
            bowlerId ?? BowlerId.New(),
            isWoman ?? ValidIsWoman,
            dateOfBirth ?? ValidDateOfBirth);

    public static IReadOnlyCollection<BowlerFacts> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new BowlerFacts(
                BowlerId.New(),
                faker.Random.Bool(),
                new DateOnly(faker.Random.Int(1950, 2010), faker.Random.Int(1, 12), faker.Random.Int(1, 28))))];
    }
}
