using Neba.Api.Features.TaxReporting;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearListingFactory
{
    public const int ValidYear = 2026;
    public const decimal ValidThresholdAmount = 2_000m;

    public static TaxYearListing Create(int? year = null, decimal? thresholdAmount = null, bool? noThreshold = null)
        => new(year ?? ValidYear, noThreshold == true ? null : thresholdAmount ?? ValidThresholdAmount);

    // Correlation: consecutive years from 2026, newest first; only 2026 has a threshold.
    internal static IReadOnlyCollection<TaxYearListing> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var newest = ValidYear + count - 1;

        return [.. Enumerable.Range(0, count).Select(i => Create(year: newest - i, noThreshold: newest - i != ValidYear))];
    }

    public static IReadOnlyCollection<TaxYearListing> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
