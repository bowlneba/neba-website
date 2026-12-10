using Neba.Api.Features.TaxReporting.ListTaxYears;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearDtoFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m; // the seeded 2026 row; a year with no row is the special case
    public const bool ValidIsCurrent = true;

    public static TaxYearDto Create(int? year = null, decimal? thresholdAmount = null, bool? noThreshold = null, bool? isCurrent = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent
        };

    // Correlation: consecutive distinct years from 2026, newest first; only 2026 has a threshold; the newest is current.
    internal static IReadOnlyCollection<TaxYearDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var newest = ValidYear + count - 1;

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var year = newest - i;
            return Create(year: year, noThreshold: year != ValidYear, isCurrent: i == 0);
        })];
    }

    public static IReadOnlyCollection<TaxYearDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
