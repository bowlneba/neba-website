using Neba.Api.Contracts.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

public static class TaxYearDetailResponseFactory
{
    public const int ValidYear = TaxYearResponseFactory.ValidYear;
    public const decimal ValidThresholdAmount = TaxYearResponseFactory.ValidThresholdAmount;
    public const bool ValidIsCurrent = true;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const decimal ValidTotalEarnings = 96_450m;

    public static TaxYearDetailResponse Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isCurrent = null,
        int? earnerCount = null,
        int? atOrOverCount = null,
        int? atOrOverWithoutSsnCount = null,
        int? leftOutCount = null,
        decimal? totalEarnings = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent,
            EarnerCount = earnerCount ?? ValidEarnerCount,
            AtOrOverCount = atOrOverCount ?? ValidAtOrOverCount,
            AtOrOverWithoutSsnCount = atOrOverWithoutSsnCount ?? ValidAtOrOverWithoutSsnCount,
            LeftOutCount = leftOutCount ?? ValidLeftOutCount,
            TotalEarnings = totalEarnings ?? ValidTotalEarnings
        };

    // Correlation: distinct years newest first from 2026, the first current; thresholds follow the seeded rows.
    // Counts: left-out <= earners; at-or-over <= earners - left-out (left-out bowlers never count as at or over);
    // no-SSN <= at-or-over. A year with no threshold has nobody at or over it.
    internal static IReadOnlyCollection<TaxYearDetailResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var year = ValidYear - i;
            var threshold = TaxYearResponseFactory.SeededThreshold(year);
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = threshold is null ? 0 : faker.Random.Int(0, earners - leftOut);

            return Create(
                year: year,
                thresholdAmount: threshold,
                noThreshold: threshold is null,
                isCurrent: i == 0,
                earnerCount: earners,
                atOrOverCount: atOrOver,
                atOrOverWithoutSsnCount: faker.Random.Int(0, atOrOver),
                leftOutCount: leftOut,
                totalEarnings: earners == 0 ? 0m : Math.Round(faker.Random.Decimal(earners * 25m, earners * 1_000m), 2));
        })];
    }

    public static IReadOnlyCollection<TaxYearDetailResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
