using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.RemovePointsListOverride;

namespace Neba.TestFactory.Series;

internal static class RemovePointsListOverrideCommandFactory
{
    public static RemovePointsListOverrideCommand Create(
        SeriesId? seriesId = null,
        StageOverrideId? overrideId = null,
        int? version = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            OverrideId = overrideId ?? StageOverrideId.New(),
            Version = version ?? 3,
        };

    public static IReadOnlyList<RemovePointsListOverrideCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            overrideId: new StageOverrideId(Ulid.BogusString(faker)),
            version: faker.Random.Int(0, 50)))];
    }
}