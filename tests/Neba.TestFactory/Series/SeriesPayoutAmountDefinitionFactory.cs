using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class SeriesPayoutAmountDefinitionFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500.00m;

    /// <summary>500.00 for position 1.</summary>
    public static SeriesPayoutAmountDefinition Create(
        int? position = null,
        decimal? amount = null)
        => new()
        {
            Position = position ?? ValidPosition,
            Amount = amount ?? ValidAmount,
        };

    internal static IReadOnlyCollection<SeriesPayoutAmountDefinition> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position => Create(position, faker.Finance.Amount(0, 2000, 2)))];
    }

    /// <summary>Positions 1..count.</summary>
    public static IReadOnlyCollection<SeriesPayoutAmountDefinition> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return Bogus(count, faker);
    }
}
