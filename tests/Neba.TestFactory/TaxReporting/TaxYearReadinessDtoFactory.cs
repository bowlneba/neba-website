using Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxYearReadinessDtoFactory
{
    public const int ValidYear = 2026;

    // IsReady derives from the checks unless passed: ready when every check is a warning.
    public static TaxYearReadinessDto Create(
        int? year = null, bool? isReady = null, IReadOnlyCollection<ReadinessCheckDto>? checks = null)
    {
        IReadOnlyCollection<ReadinessCheckDto> allChecks = checks ?? [];

        return new()
        {
            Year = year ?? ValidYear,
            IsReady = isReady ?? allChecks.All(check => check.IsWarning),
            Checks = allChecks
        };
    }

    // Correlation: distinct years; IsReady follows the checks.
    internal static IReadOnlyCollection<TaxYearReadinessDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(i =>
            Create(year: ValidYear + i, checks: ReadinessCheckDtoFactory.Bogus(faker.Random.Int(0, 4), faker)))];
    }

    public static IReadOnlyCollection<TaxYearReadinessDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
