using Bogus;

using Neba.Api.Contracts.TaxReporting.GetTaxPay;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.TaxReporting;

public static class TaxPayAmountResponseFactory
{
    public const string ValidBowlerName = "Kowalski, Pat";
    public const decimal ValidAmount = 4_800m;
    public const int ValidEntryCountWhenSet = 100;
    public const bool ValidIsCountChanged = false;
    public const string ValidEnteredByName = "Dana Reyes";
    public const uint ValidVersion = 1;
    public const bool ValidCanBeChosen = true;
    public const bool ValidNeedsCorrection = false;
    public static readonly DateTimeOffset ValidEnteredAtUtc = new(2027, 1, 9, 19, 14, 0, TimeSpan.Zero);

    public static TaxPayAmountResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        decimal? amount = null,
        int? entryCountWhenSet = null,
        bool? isCountChanged = null,
        string? enteredByName = null,
        DateTimeOffset? enteredAtUtc = null,
        uint? version = null,
        bool? canBeChosen = null,
        string? returnStatus = null,
        bool? needsCorrection = null)
        => new()
        {
            BowlerId = (bowlerId ?? BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Amount = amount ?? ValidAmount,
            EntryCountWhenSet = entryCountWhenSet ?? ValidEntryCountWhenSet,
            IsCountChanged = isCountChanged ?? ValidIsCountChanged,
            EnteredByName = enteredByName ?? ValidEnteredByName,
            EnteredAtUtc = enteredAtUtc ?? ValidEnteredAtUtc,
            Version = version ?? ValidVersion,
            CanBeChosen = canBeChosen ?? ValidCanBeChosen,
            ReturnStatus = returnStatus,
            NeedsCorrection = needsCorrection ?? ValidNeedsCorrection,
        };

    // Correlation: one distinct bowler per row; the amount is whole cents; later rows were entered later.
    internal static IReadOnlyCollection<TaxPayAmountResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            enteredAtUtc: ValidEnteredAtUtc.AddMinutes(faker.Random.Int(0, 10_000)),
            version: (uint)faker.Random.Int(1, 500)))];
    }

    public static IReadOnlyCollection<TaxPayAmountResponse> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
