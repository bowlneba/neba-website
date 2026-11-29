using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class PointsListBowlerDtoFactory
{
    public static PointsListBowlerDto Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        int? points = null)
        => new(bowlerId ?? new BowlerId("01JBQ5Y7K3M9N2P4R6T8V0W2A2"), bowlerName ?? "Pat Point", points ?? 412);

    public static IReadOnlyList<PointsListBowlerDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: faker.Name.FullName(),
            points: faker.Random.Int(1, 900)))];
    }
}