using Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;
using Neba.Api.Features.Series.Domain;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

public static class SeriesPayoutEarningResponseFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public static readonly DateOnly ValidPayoutDate = new(2026, 10, 4);
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 750m;

    public static SeriesPayoutEarningResponse Create(
        SeriesId? seriesId = null,
        string? seriesName = null,
        DateOnly? payoutDate = null,
        int? position = null,
        decimal? amount = null)
        => new()
        {
            SeriesId = (seriesId ?? SeriesId.New()).Value.ToString(),
            SeriesName = seriesName ?? ValidSeriesName,
            PayoutDate = payoutDate ?? ValidPayoutDate,
            Position = position ?? ValidPosition,
            Amount = amount ?? ValidAmount
        };

    // Correlation: payout dates ascending inside 2026.
    internal static IReadOnlyCollection<SeriesPayoutEarningResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var start = new DateOnly(2026, 3, 1);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            seriesName: faker.Random.Words(3),
            payoutDate: start.AddDays(i * 60),
            position: faker.Random.Int(1, 16),
            amount: Math.Round(faker.Random.Decimal(50, 2_000), 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutEarningResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
