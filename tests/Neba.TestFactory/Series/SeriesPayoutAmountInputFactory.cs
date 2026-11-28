using Neba.Api.Contracts.Series;

namespace Neba.TestFactory.Series;

public static class SeriesPayoutAmountInputFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500.00m;

    public static SeriesPayoutAmountInput Create(
        int? position = null,
        decimal? amount = null)
        => new()
        {
            Position = position ?? ValidPosition,
            Amount = amount ?? ValidAmount,
        };

    internal static IReadOnlyCollection<SeriesPayoutAmountInput> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position => Create(position, faker.Finance.Amount(0, 2000, 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutAmountInput> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
