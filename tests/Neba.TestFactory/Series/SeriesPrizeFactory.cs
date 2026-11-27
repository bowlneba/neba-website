using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class SeriesPrizeFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500.00m;

    /// <summary>500.00 for position 1.</summary>
    public static SeriesPrize Create(
        int? position = null,
        decimal? amount = null)
    {
        var result = SeriesPrize.Create(position ?? ValidPosition, amount ?? ValidAmount);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create series prize: {result.Errors[0].Description}")
            : result.Value;
    }

    internal static IReadOnlyCollection<SeriesPrize> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position => Create(position, faker.Finance.Amount(0, 2000, 2)))];
    }

    /// <summary>Positions 1..count.</summary>
    public static IReadOnlyCollection<SeriesPrize> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return Bogus(count, faker);
    }
}
