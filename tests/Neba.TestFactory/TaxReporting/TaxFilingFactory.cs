using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxFilingFactory
{
    public const int ValidTaxYear = 2026;
    public const int ValidReturnCount = 1;
    public const decimal ValidTotalAmount = 2_500m;
    public static readonly DateTimeOffset ValidAt = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    public static TaxFiling Create(
        TaxFilingKind? kind = null,
        TaxForm? form = null,
        int? taxYear = null,
        FilingActor? actor = null,
        int? returnCount = null,
        decimal? totalAmount = null,
        DateTimeOffset? requestedAt = null)
        => TaxFiling.Create(
            kind ?? TaxFilingKind.Prepare,
            form ?? TaxForm.Misc1099,
            taxYear ?? ValidTaxYear,
            actor ?? FilingActorFactory.Create(),
            returnCount ?? ValidReturnCount,
            totalAmount ?? ValidTotalAmount,
            requestedAt ?? ValidAt).Value;

    public static TaxFiling CreateRunning(TaxFilingKind? kind = null, int? returnCount = null, DateTimeOffset? at = null)
    {
        var filing = Create(kind: kind, returnCount: returnCount, requestedAt: at);
        filing.Start(at ?? ValidAt);

        return filing;
    }

    public static TaxFiling CreateCompleted(
        TaxFilingKind? kind = null, int? returnCount = null, int? taxYear = null, TaxForm? form = null)
    {
        var filing = Create(kind: kind, form: form, taxYear: taxYear, returnCount: returnCount);
        filing.Start(ValidAt);
        filing.Complete(ValidAt);

        return filing;
    }

    public static TaxFiling CreateFailed(TaxFilingKind? kind = null, TaxFilingFailure? failure = null)
    {
        var filing = CreateRunning(kind);
        filing.Fail(failure ?? TaxFilingFailure.NotSent, ValidAt);

        return filing;
    }

    public static IReadOnlyCollection<TaxFiling> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            returnCount: faker.Random.Int(1, 50),
            totalAmount: faker.Random.Int(2_000, 90_000)))];
    }
}