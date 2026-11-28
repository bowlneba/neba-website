using Neba.Api.Features.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

internal static class SeriesPrizeDtoFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500m;

    public static SeriesPrizeDto Create(int? position = null, decimal? amount = null)
        => new(position ?? ValidPosition, amount ?? ValidAmount);

    internal static IReadOnlyList<SeriesPrizeDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position => Create(position, faker.Random.Int(1, 100) * 10m))];
    }

    public static IReadOnlyList<SeriesPrizeDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
