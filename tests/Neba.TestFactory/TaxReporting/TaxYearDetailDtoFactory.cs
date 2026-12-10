using Neba.Api.Features.TaxReporting.GetTaxYear;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearDetailDtoFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m;
    public const bool ValidIsCurrent = true;
    public const int ValidEarnerCount = 120;
    public const int ValidAtOrOverCount = 18;
    public const int ValidAtOrOverWithoutSsnCount = 4;
    public const int ValidLeftOutCount = 2;
    public const decimal ValidTotalEarnings = 96_450m;

    public static TaxYearDetailDto Create(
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

    // Correlation: withoutSsn <= atOrOver <= earners - leftOut; leftOut <= earners.
    internal static IReadOnlyCollection<TaxYearDetailDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var earners = faker.Random.Int(0, 400);
            var leftOut = faker.Random.Int(0, Math.Min(earners, 5));
            var atOrOver = faker.Random.Int(0, earners - leftOut);

            return Create(
                year: ValidYear + i,
                isCurrent: i == 0,
                earnerCount: earners,
                atOrOverCount: atOrOver,
                atOrOverWithoutSsnCount: faker.Random.Int(0, atOrOver),
                leftOutCount: leftOut,
                totalEarnings: Math.Round(faker.Random.Decimal(0, 150_000), 2));
        })];
    }

    public static IReadOnlyCollection<TaxYearDetailDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
