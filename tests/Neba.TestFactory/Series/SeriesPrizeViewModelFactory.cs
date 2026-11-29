using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class SeriesPrizeViewModelFactory
{
    public static SeriesPrizeViewModel Create(
        int? position = null,
        decimal? amount = null)
        => new(position ?? 1, amount ?? 500m);

    public static IReadOnlyList<SeriesPrizeViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            position: faker.Random.Int(1, 20),
            amount: faker.Finance.Amount(0, 2000)))];
    }
}