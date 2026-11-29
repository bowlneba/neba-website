using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.MakePointsListOfficial;

namespace Neba.TestFactory.Series;

public static class MakePointsListOfficialRequestFactory
{
    public static MakePointsListOfficialRequest Create(
        string? id = null,
        int? version = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            Official = new PointsListVersionInput { Version = version ?? 3 },
        };

    public static IReadOnlyList<MakePointsListOfficialRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: Ulid.BogusString(faker),
            version: faker.Random.Int(0, 50)))];
    }
}