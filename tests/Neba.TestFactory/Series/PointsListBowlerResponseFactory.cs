using Neba.Api.Contracts.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

public static class PointsListBowlerResponseFactory
{
    public static PointsListBowlerResponse Create(
        string? bowlerId = null,
        string? bowlerName = null,
        int? points = null)
        => new()
        {
            BowlerId = bowlerId ?? "01JBQ5Y7K3M9N2P4R6T8V0W2A2",
            BowlerName = bowlerName ?? "Pat Point",
            Points = points ?? 412,
        };

    public static IReadOnlyList<PointsListBowlerResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: Ulid.BogusString(faker),
            bowlerName: faker.Name.FullName(),
            points: faker.Random.Int(1, 900)))];
    }
}