using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayAmountFactory
{
    public const int ValidTaxYear = TaxFilingFactory.ValidTaxYear;
    public const decimal ValidAmount = 1_500m;
    public const int ValidEntryCountWhenSet = 40;
    public const string ValidEnteredBy = FilingActorFactory.ValidId;
    public const string ValidEnteredByName = FilingActorFactory.ValidName;
    public static readonly DateTimeOffset ValidEnteredAtUtc = new(2026, 12, 20, 15, 0, 0, TimeSpan.Zero);

    public static TaxPayAmount Create(
        BowlerId? bowlerId = null,
        int? taxYear = null,
        decimal? amount = null,
        int? entryCountWhenSet = null,
        string? enteredBy = null,
        string? enteredByName = null,
        DateTimeOffset? enteredAtUtc = null)
    {
        var result = TaxPayAmount.Create(
            bowlerId ?? BowlerId.New(),
            taxYear ?? ValidTaxYear,
            amount ?? ValidAmount,
            new FilingActor(enteredBy ?? ValidEnteredBy, enteredByName ?? ValidEnteredByName, null),
            entryCountWhenSet ?? ValidEntryCountWhenSet,
            enteredAtUtc ?? ValidEnteredAtUtc,
            isDeceased: false);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create tax pay amount: {result.Errors[0].Description}")
            : result.Value;
    }

    // One distinct bowler per row, so a batch saves together.
    public static IReadOnlyCollection<TaxPayAmount> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            enteredBy: Ulid.BogusString(faker),
            enteredByName: faker.Internet.Email(),
            enteredAtUtc: ValidEnteredAtUtc.AddMinutes(faker.Random.Int(0, 10_000))))];
    }
}