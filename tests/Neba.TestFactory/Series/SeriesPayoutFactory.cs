using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class SeriesPayoutFactory
{
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 500.00m;

    /// <summary>500.00 for position 1. It persists only through the Series and needs a stored bowler.</summary>
    public static SeriesPayout Create(
        int? position = null,
        BowlerId? bowlerId = null,
        decimal? amount = null)
    {
        var result = SeriesPayout.Create(position ?? ValidPosition, bowlerId ?? BowlerId.New(), amount ?? ValidAmount);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create series payout: {result.Errors[0].Description}")
            : result.Value;
    }

    internal static IReadOnlyCollection<SeriesPayout> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(1, count).Select(position => Create(
            position,
            new BowlerId(Ulid.BogusString(faker)),
            faker.Finance.Amount(0, 2000, 2)))];
    }

    /// <summary>Positions 1..count, each a new bowler.</summary>
    public static IReadOnlyCollection<SeriesPayout> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return Bogus(count, faker);
    }
}
