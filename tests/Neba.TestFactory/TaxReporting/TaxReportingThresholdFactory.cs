using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxReportingThresholdFactory
{
    // An unseeded year, so a threshold built here never collides with the migration's 2025/2026 rows.
    public const int ValidTaxYear = 2099;
    public const decimal ValidAmount = 600m;

    public static TaxReportingThreshold Create(int? taxYear = null, decimal? amount = null)
        => TaxReportingThreshold.Create(taxYear ?? ValidTaxYear, amount ?? ValidAmount);

    // Correlation: distinct years (the key), all clear of the seeded 2025 and 2026.
    internal static IReadOnlyCollection<TaxReportingThreshold> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var years = UniquePool.Create(Enumerable.Range(2027, 74), faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            taxYear: years.GetNext(),
            amount: faker.PickRandom(600m, 2_000m, 2_500m)))];
    }

    public static IReadOnlyCollection<TaxReportingThreshold> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}