using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class YearlyEarningsTotalFactory
{
    public const decimal ValidTournamentPrizeMoney = 1_500m;
    public const decimal ValidSeriesPayouts = 750m;
    public const decimal ValidPay = 0m;

    public static YearlyEarningsTotal Create(decimal? tournamentPrizeMoney = null, decimal? seriesPayouts = null, decimal? pay = null)
        => new(tournamentPrizeMoney ?? ValidTournamentPrizeMoney, seriesPayouts ?? ValidSeriesPayouts, pay ?? ValidPay);

    internal static IReadOnlyCollection<YearlyEarningsTotal> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            Math.Round(faker.Random.Decimal(0, 4_000), 2),
            faker.Random.Bool(0.3f) ? Math.Round(faker.Random.Decimal(0, 2_000), 2) : 0m))];
    }

    public static IReadOnlyCollection<YearlyEarningsTotal> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}