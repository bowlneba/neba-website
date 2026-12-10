using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

public static class TaxYearReadinessResponseFactory
{
    public const int ValidYear = TaxYearResponseFactory.ValidYear;

    // IsReady follows the checks unless passed: ready only when no check blocks. Create() is a ready year, no checks.
    public static TaxYearReadinessResponse Create(
        int? year = null,
        bool? isReady = null,
        IReadOnlyCollection<ReadinessCheckResponse>? checks = null)
    {
        IReadOnlyCollection<ReadinessCheckResponse> allChecks = checks ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            IsReady = isReady ?? allChecks.All(check => check.Severity != ReadinessSeverityValues.Blocking),
            Checks = allChecks
        };
    }

    // Correlation: distinct years newest first; IsReady only when nothing blocks.
    internal static IReadOnlyCollection<TaxYearReadinessResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            year: ValidYear - i,
            checks: ReadinessCheckResponseFactory.Bogus(faker.Random.Int(0, 4), faker)))];
    }

    public static IReadOnlyCollection<TaxYearReadinessResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
