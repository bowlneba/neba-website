using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.MakePointsListOfficial;

namespace Neba.TestFactory.Series;

internal static class MakePointsListOfficialCommandFactory
{
    public static MakePointsListOfficialCommand Create(
        SeriesId? seriesId = null,
        int? version = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? 3,
        };

    public static IReadOnlyList<MakePointsListOfficialCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            version: faker.Random.Int(0, 50)))];
    }
}