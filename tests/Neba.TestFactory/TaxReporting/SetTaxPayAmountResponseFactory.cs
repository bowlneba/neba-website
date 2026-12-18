using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

public static class SetTaxPayAmountResponseFactory
{
    public const decimal ValidAmount = 2_500m;
    public const int ValidEntryCountWhenSet = 100;
    public const string ValidEnteredByName = "Dana Reyes";
    public const uint ValidVersion = 2;
    public const bool ValidYearReopened = false;
    public static readonly DateTimeOffset ValidEnteredAtUtc = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    public static SetTaxPayAmountResponse Create(
        decimal? amount = null, int? entryCountWhenSet = null, string? enteredByName = null,
        DateTimeOffset? enteredAtUtc = null, uint? version = null, bool? yearReopened = null)
        => new()
        {
            Amount = amount ?? ValidAmount,
            EntryCountWhenSet = entryCountWhenSet ?? ValidEntryCountWhenSet,
            EnteredByName = enteredByName ?? ValidEnteredByName,
            EnteredAtUtc = enteredAtUtc ?? ValidEnteredAtUtc,
            Version = version ?? ValidVersion,
            YearReopened = yearReopened ?? ValidYearReopened,
        };

    public static IReadOnlyCollection<SetTaxPayAmountResponse> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            version: (uint)faker.Random.Int(1, 500)))];
    }
}
