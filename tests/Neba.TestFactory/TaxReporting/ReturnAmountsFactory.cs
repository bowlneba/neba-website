using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class ReturnAmountsFactory
{
    public const decimal ValidPrizeMoney = 2_500m;

    public static ReturnAmounts Create(decimal? prizeMoney = null, decimal? seriesPayouts = null)
        => ReturnAmounts.Create(YearlyEarningsTotalFactory.Create(
            prizeMoney ?? ValidPrizeMoney, seriesPayouts ?? 0m)).Value;

    public static IReadOnlyCollection<ReturnAmounts> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Int(2_000, 9_000)))];
    }
}
