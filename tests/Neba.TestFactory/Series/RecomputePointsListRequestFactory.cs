using Neba.Api.Contracts.Series.RecomputePointsList;

namespace Neba.TestFactory.Series;

public static class RecomputePointsListRequestFactory
{
    public static RecomputePointsListRequest Create(
        string? id = null,
        RecomputePointsListInput? recomputation = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            Recomputation = recomputation ?? RecomputePointsListInputFactory.Create(),
        };

    public static IReadOnlyList<RecomputePointsListRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: Ulid.BogusString(faker),
            recomputation: RecomputePointsListInputFactory.Create(faker.Random.Int(0, 50), faker.Random.Bool())))];
    }
}