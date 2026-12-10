using Neba.Api.Features.TaxReporting;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsOverviewFactory
{
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const decimal ValidTotalEarnings = 96_450m;

    public static YearlyEarningsOverview Create(
        int? earnerCount = null, int? atOrOverCount = null, int? atOrOverWithoutSsnCount = null, int? leftOutCount = null, decimal? totalEarnings = null)
        => new(
            earnerCount ?? ValidEarnerCount,
            atOrOverCount ?? ValidAtOrOverCount,
            atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            leftOutCount ?? ValidLeftOutCount,
            totalEarnings ?? ValidTotalEarnings);

    // Correlation: withoutSsn <= atOrOver <= earners - leftOut.
    internal static IReadOnlyCollection<YearlyEarningsOverview> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);
            return Create(earners, atOrOver, faker.Random.Int(0, atOrOver), leftOut, Math.Round(faker.Random.Decimal(0, 150_000), 2));
        })];
    }

    public static IReadOnlyCollection<YearlyEarningsOverview> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
