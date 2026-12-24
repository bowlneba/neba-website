using Bogus;

using Neba.Api.Features.Tournaments.ListRegistrations;

namespace Neba.TestFactory.Tournaments;

internal static class LanePairDtoFactory
{
    public const int ValidFirstLane = 1;
    public const int ValidMaxBowlers = 5;

    internal static LanePairDto Create(int? firstLane = null, int? maxBowlers = null, bool hasMax = true)
        => new()
        {
            FirstLane = firstLane ?? ValidFirstLane,
            MaxBowlers = hasMax ? maxBowlers ?? ValidMaxBowlers : null
        };

    /// <summary>Pairs in a row.</summary>
    internal static IReadOnlyCollection<LanePairDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        var first = faker.Random.Int(0, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(firstLane: ((first + i) * 2) + 1))];
    }
}
