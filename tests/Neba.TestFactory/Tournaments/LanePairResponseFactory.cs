using Bogus;

using Neba.Api.Contracts.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

public static class LanePairResponseFactory
{
    public const int ValidFirstLane = 1;
    public const int ValidMaxBowlers = 5;

    public static LanePairResponse Create(int? firstLane = null, int? maxBowlers = null, bool hasMax = true)
        => new()
        {
            FirstLane = firstLane ?? ValidFirstLane,
            MaxBowlers = hasMax ? maxBowlers ?? ValidMaxBowlers : null
        };

    /// <summary>Pairs in a row.</summary>
    public static IReadOnlyCollection<LanePairResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        var first = faker.Random.Int(0, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(firstLane: ((first + i) * 2) + 1))];
    }
}
