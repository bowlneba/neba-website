using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayAmountChangeFactory
{
    public const int ValidTaxYear = TaxFilingFactory.ValidTaxYear;
    public const decimal ValidOldAmount = 1_000m;
    public const decimal ValidNewAmount = 1_500m;
    public const int ValidEntryCount = 40;
    public const string ValidChangedBy = FilingActorFactory.ValidId;
    public const string ValidChangedByName = FilingActorFactory.ValidName;
    public static readonly DateTimeOffset ValidChangedAtUtc = new(2026, 12, 20, 15, 0, 0, TimeSpan.Zero);

    // The default is an add: no old amount.
    public static TaxPayAmountChange Create(
        BowlerId? bowlerId = null,
        int? taxYear = null,
        decimal? oldAmount = null,
        decimal? newAmount = null,
        bool isRemoval = false,
        int? entryCount = null,
        string? changedBy = null,
        string? changedByName = null,
        DateTimeOffset? changedAtUtc = null)
        => TaxPayAmountChange.Create(
            bowlerId ?? BowlerId.New(),
            taxYear ?? ValidTaxYear,
            isRemoval ? oldAmount ?? ValidOldAmount : oldAmount,
            isRemoval ? null : newAmount ?? ValidNewAmount,
            entryCount ?? ValidEntryCount,
            new FilingActor(changedBy ?? ValidChangedBy, changedByName ?? ValidChangedByName, null),
            changedAtUtc ?? ValidChangedAtUtc);

    // Cycles add, change, removal.
    public static IReadOnlyCollection<TaxPayAmountChange> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            oldAmount: index % 3 == 0 ? null : Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            newAmount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            isRemoval: index % 3 == 2,
            entryCount: faker.Random.Int(0, 200),
            changedBy: Ulid.BogusString(faker),
            changedByName: faker.Internet.Email(),
            changedAtUtc: ValidChangedAtUtc.AddMinutes(faker.Random.Int(0, 10_000))))];
    }
}