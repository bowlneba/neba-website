using Neba.Api.Contracts.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

public static class SeriesPointsListResponseFactory
{
    public static SeriesPointsListResponse Create(
        DateOnly? asOf = null,
        IReadOnlyList<PointsListBowlerResponse>? bowlers = null)
        => new()
        {
            AsOf = asOf ?? new DateOnly(2025, 6, 28),
            Bowlers = bowlers ?? [PointsListBowlerResponseFactory.Create()],
        };

    public static IReadOnlyList<SeriesPointsListResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlers: PointsListBowlerResponseFactory.Bogus(2, faker.Random.Int())))];
    }
}