using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class PublicPointsListDtoFactory
{
    public static PublicPointsListDto Create(
        DateOnly? asOf = null,
        IReadOnlyList<PointsListBowlerDto>? bowlers = null)
        => new(asOf ?? new DateOnly(2025, 6, 28), bowlers ?? [PointsListBowlerDtoFactory.Create()]);

    public static IReadOnlyList<PublicPointsListDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlers: PointsListBowlerDtoFactory.Bogus(2, faker.Random.Int())))];
    }
}