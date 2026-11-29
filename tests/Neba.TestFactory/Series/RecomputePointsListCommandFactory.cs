using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Series.RecomputePointsList;

namespace Neba.TestFactory.Series;

internal static class RecomputePointsListCommandFactory
{
    public static RecomputePointsListCommand Create(
        SeriesId? seriesId = null,
        int? version = null,
        bool? confirmResetOfficial = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            Version = version ?? 3,
            ConfirmResetOfficial = confirmResetOfficial ?? false,
        };

    public static IReadOnlyList<RecomputePointsListCommand> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            version: faker.Random.Int(0, 50),
            confirmResetOfficial: faker.Random.Bool()))];
    }
}