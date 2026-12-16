using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsCountsDtoFactory
{
    public const int ValidYear = 2026;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const int ValidTinCheckableCount = 12;

    public static YearlyEarningsCountsDto Create(
        int? year = null, int? earnerCount = null, int? atOrOverCount = null, int? atOrOverWithoutSsnCount = null, int? leftOutCount = null,
        int? tinCheckableCount = null)
        => new()
        {
            Year = year ?? ValidYear,
            EarnerCount = earnerCount ?? ValidEarnerCount,
            AtOrOverCount = atOrOverCount ?? ValidAtOrOverCount,
            AtOrOverWithoutSsnCount = atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            LeftOutCount = leftOutCount ?? ValidLeftOutCount,
            TinCheckableCount = tinCheckableCount ?? ValidTinCheckableCount
        };

    // Correlation: withoutSsn <= atOrOver <= earners - leftOut; consecutive years.
    internal static IReadOnlyCollection<YearlyEarningsCountsDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);
            return Create(ValidYear + i, earners, atOrOver, faker.Random.Int(0, atOrOver), leftOut);
        })];
    }

    public static IReadOnlyCollection<YearlyEarningsCountsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}