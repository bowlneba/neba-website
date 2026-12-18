using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayYearFactory
{
    public const int ValidTaxYear = TaxFilingFactory.ValidTaxYear;
    public const string ValidCompletedBy = FilingActorFactory.ValidId;
    public const string ValidCompletedByName = FilingActorFactory.ValidName;
    public static readonly DateTimeOffset ValidCompletedAtUtc = new(2027, 1, 5, 15, 0, 0, TimeSpan.Zero);

    public static TaxPayYear Create(
        int? taxYear = null,
        string? completedBy = null,
        string? completedByName = null,
        DateTimeOffset? completedAtUtc = null)
    {
        var result = TaxPayYear.MarkComplete(
            taxYear ?? ValidTaxYear,
            new FilingActor(completedBy ?? ValidCompletedBy, completedByName ?? ValidCompletedByName, null),
            completedAtUtc ?? ValidCompletedAtUtc,
            hasWarnings: false,
            acknowledged: false);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create tax pay year: {result.Errors[0].Description}")
            : result.Value;
    }

    // The year is the key, so a batch counts up from ValidTaxYear.
    public static IReadOnlyCollection<TaxPayYear> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            taxYear: ValidTaxYear + index,
            completedBy: Ulid.BogusString(faker),
            completedByName: faker.Internet.Email()))];
    }
}
