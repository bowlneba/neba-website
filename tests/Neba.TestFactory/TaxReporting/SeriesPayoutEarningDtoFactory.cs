using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

internal static class SeriesPayoutEarningDtoFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public static readonly DateOnly ValidPayoutDate = new(2026, 10, 4);
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 750m;

    public static SeriesPayoutEarningDto Create(
        SeriesId? seriesId = null, string? seriesName = null, DateOnly? payoutDate = null, int? position = null, decimal? amount = null)
        => new()
        {
            SeriesId = seriesId ?? SeriesId.New(),
            SeriesName = seriesName ?? ValidSeriesName,
            PayoutDate = payoutDate ?? ValidPayoutDate,
            Position = position ?? ValidPosition,
            Amount = amount ?? ValidAmount
        };

    internal static IReadOnlyCollection<SeriesPayoutEarningDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            seriesId: new SeriesId(Ulid.BogusString(faker)),
            seriesName: faker.Random.Words(3),
            payoutDate: faker.Date.BetweenDateOnly(new DateOnly(2026, 1, 3), new DateOnly(2026, 12, 31)),
            position: faker.Random.Int(1, 16),
            amount: Math.Round(faker.Random.Decimal(50, 2_000), 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutEarningDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
