using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetTaxPay;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxPayAmountDtoFactory
{
    public const string ValidBowlerName = "Smith, Pat";
    public const uint ValidVersion = 1234;

    public static TaxPayAmountDto Create(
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
            BowlerId = bowlerId ?? BowlerId.New(),
            BowlerName = bowlerName ?? ValidBowlerName,
            Amount = amount ?? TaxPayAmountFactory.ValidAmount,
            EntryCountWhenSet = entryCountWhenSet ?? TaxPayAmountFactory.ValidEntryCountWhenSet,
            IsCountChanged = isCountChanged ?? false,
            EnteredByName = enteredByName ?? TaxPayAmountFactory.ValidEnteredByName,
            EnteredAtUtc = enteredAtUtc ?? TaxPayAmountFactory.ValidEnteredAtUtc,
            Version = version ?? ValidVersion,
            CanBeChosen = canBeChosen ?? true,
            ReturnStatus = returnStatus,
            NeedsCorrection = needsCorrection ?? false
        };

    internal static IReadOnlyCollection<TaxPayAmountDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 800),
            isCountChanged: index % 2 == 1,
            enteredByName: faker.Internet.Email(),
            version: faker.Random.UInt(1, 9_999)))];
    }

    public static IReadOnlyCollection<TaxPayAmountDto> Bogus(int count, int? seed = null)
        => Bogus(count, SeededFaker.Create(seed));
}
