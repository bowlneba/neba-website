using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class PlacementPlayFactory
{
    /// <summary>Read, with no match play and no blocks.</summary>
    public static PlacementPlay Create(
        IReadOnlyDictionary<BowlerId, MatchPlayFinish>? matchPlay = null,
        IReadOnlyDictionary<BowlerId, QualifyingBlock>? blocks = null,
        string? problem = null)
        => new()
        {
            Problem = problem,
            MatchPlay = matchPlay ?? new Dictionary<BowlerId, MatchPlayFinish>(),
            Blocks = blocks ?? new Dictionary<BowlerId, QualifyingBlock>(),
        };

    public static IReadOnlyList<PlacementPlay> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            matchPlay: MatchPlayFinishFactory.Bogus(8, faker.Random.Int())
                .ToDictionary(_ => new BowlerId(Ulid.BogusString(faker)))))];
    }
}
