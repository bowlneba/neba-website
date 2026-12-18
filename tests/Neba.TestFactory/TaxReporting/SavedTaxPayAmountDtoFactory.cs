using Neba.Api.Features.TaxReporting.SetTaxPayAmount;

namespace Neba.TestFactory.TaxReporting;

internal static class SavedTaxPayAmountDtoFactory
{
    public const uint ValidVersion = 1;

    public static SavedTaxPayAmountDto Create(
        decimal? amount = null,
        int? entryCountWhenSet = null,
        string? enteredByName = null,
        DateTimeOffset? enteredAtUtc = null,
        uint? version = null,
        bool? yearReopened = null)
        => new(
            amount ?? TaxPayAmountFactory.ValidAmount,
            entryCountWhenSet ?? TaxPayAmountFactory.ValidEntryCountWhenSet,
            enteredByName ?? TaxPayAmountFactory.ValidEnteredByName,
            enteredAtUtc ?? TaxPayAmountFactory.ValidEnteredAtUtc,
            version ?? ValidVersion,
            yearReopened ?? false);

    public static IReadOnlyCollection<SavedTaxPayAmountDto> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            amount: Math.Round(faker.Random.Decimal(100m, 9_999m), 2),
            entryCountWhenSet: faker.Random.Int(0, 200),
            enteredByName: faker.Internet.Email(),
            version: faker.Random.UInt(1, 9_999)))];
    }
}