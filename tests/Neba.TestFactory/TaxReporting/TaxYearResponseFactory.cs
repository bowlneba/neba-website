using Neba.Api.Contracts.TaxReporting.ListTaxYears;

namespace Neba.TestFactory.TaxReporting;

public static class TaxYearResponseFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m; // the seeded 2026 row
    public const decimal Threshold2025 = 600m;          // the seeded 2025 row
    public const bool ValidIsCurrent = true;

    /// <summary>Pass <paramref name="noThreshold"/> for a year with no threshold row.</summary>
    public static TaxYearResponse Create(
        int? year = null,
        decimal? thresholdAmount = null,
        bool? noThreshold = null,
        bool? isCurrent = null)
        => new()
        {
            Year = year ?? ValidYear,
            ThresholdAmount = noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount,
            IsCurrent = isCurrent ?? ValidIsCurrent
        };

    /// <summary>The threshold the migration seeds for <paramref name="year"/>, or null.</summary>
    internal static decimal? SeededThreshold(int year)
        => year switch
        {
            2025 => Threshold2025,
            2026 => ValidThresholdAmount,
            _ => null
        };

    // Correlation: distinct consecutive years, newest first. Exactly one is current, and it is always 2026: either the
    // newest or the second (a scheduled tournament can list next year first). Thresholds follow the seeded rows.
    internal static IReadOnlyCollection<TaxYearResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var currentIndex = count > 1 ? faker.Random.Int(0, 1) : 0;
        var newest = ValidYear + currentIndex;

        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var year = newest - i;
            var threshold = SeededThreshold(year);

            return Create(
                year: year,
                thresholdAmount: threshold,
                noThreshold: threshold is null,
                isCurrent: i == currentIndex);
        })];
    }

    public static IReadOnlyCollection<TaxYearResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
