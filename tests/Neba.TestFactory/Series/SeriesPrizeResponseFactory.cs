using Neba.Api.Contracts.Series.GetSeriesAdvancers;

namespace Neba.TestFactory.Series;

public static class SeriesPrizeResponseFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500m;

    public static SeriesPrizeResponse Create(int? position = null, decimal? amount = null)
        => new() { Position = position ?? ValidPosition, Amount = amount ?? ValidAmount };

    internal static IReadOnlyList<SeriesPrizeResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position => Create(position, faker.Random.Int(1, 100) * 10m))];
    }

    public static IReadOnlyList<SeriesPrizeResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
