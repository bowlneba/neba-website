using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class SeriesAdvancersDtoFactory
{
    /// <summary>Nothing settled yet: no Stages, point list, Champion or prize fund.</summary>
    public static SeriesAdvancersDto Create(
        IReadOnlyList<StageAdvancersDto>? stages = null,
        SeriesChampionDto? champion = null,
        PublicPointsListDto? pointsList = null,
        IReadOnlyList<SeriesPrizeDto>? prizeFund = null)
        => new(stages ?? [])
        {
            Champion = champion,
            PointsList = pointsList,
            PrizeFund = prizeFund ?? [],
        };

    public static IReadOnlyList<SeriesAdvancersDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(StageAdvancersDtoFactory.Bogus(1, faker.Random.Int())))];
    }
}