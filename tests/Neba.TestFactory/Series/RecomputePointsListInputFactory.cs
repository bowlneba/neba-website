using Bogus;

using Neba.Api.Contracts.Series.RecomputePointsList;

namespace Neba.TestFactory.Series;

public static class RecomputePointsListInputFactory
{
    public const int ValidVersion = 3;

    public static RecomputePointsListInput Create(
        int? version = null,
        bool? confirmResetOfficial = null)
        => new()
        {
            Version = version ?? ValidVersion,
            ConfirmResetOfficial = confirmResetOfficial ?? false,
        };

    public static IReadOnlyCollection<RecomputePointsListInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            version: faker.Random.Int(0, 50),
            confirmResetOfficial: faker.Random.Bool()))];
    }
}