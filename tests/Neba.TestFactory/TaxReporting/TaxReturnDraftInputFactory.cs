using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.TestFactory.TaxReporting;

internal static class TaxReturnDraftInputFactory
{
    public const string ValidEmail = "bowler@example.com";

    public static TaxReturnDraftInput Create(
        RecipientName? name = null,
        RecipientAddress? address = null,
        string? email = ValidEmail,
        ReturnAmounts? amounts = null,
        string? ssnHash = null)
        => new(
            name ?? RecipientNameFactory.Create(),
            address ?? RecipientAddressFactory.Create(),
            email,
            amounts ?? ReturnAmountsFactory.Create(),
            ssnHash ?? BowlerTaxProfileFactory.ValidSsnHash);

    public static IReadOnlyCollection<TaxReturnDraftInput> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            amounts: ReturnAmountsFactory.Create(faker.Random.Int(2_000, 9_000)),
            ssnHash: faker.Random.String2(43) + "="))];
    }
}
