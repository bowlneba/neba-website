using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.TestFactory.Series;

namespace Neba.TestFactory.TaxReporting;

internal static class SeriesPayoutEarningRowFactory
{
    public const string ValidSeriesName = SeriesFactory.ValidName;
    public static readonly DateOnly ValidPayoutDate = new(2026, 10, 4);
    public const int ValidPosition = 1;
    public const decimal ValidAmount = 750m;

    public static SeriesPayoutEarningRow Create(
        SeriesId? seriesId = null, string? seriesName = null, DateOnly? payoutDate = null, int? position = null, decimal? amount = null)
        => new(seriesId ?? SeriesId.New(), seriesName ?? ValidSeriesName, payoutDate ?? ValidPayoutDate, position ?? ValidPosition, amount ?? ValidAmount);

    internal static IReadOnlyCollection<SeriesPayoutEarningRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new SeriesId(Ulid.BogusString(faker)), faker.Random.Words(3),
            faker.Date.BetweenDateOnly(new DateOnly(2026, 1, 3), new DateOnly(2026, 12, 31)),
            faker.Random.Int(1, 16), Math.Round(faker.Random.Decimal(50, 2_000), 2)))];
    }

    public static IReadOnlyCollection<SeriesPayoutEarningRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
