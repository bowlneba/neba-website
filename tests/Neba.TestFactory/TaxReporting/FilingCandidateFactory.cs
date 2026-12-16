using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.TaxReporting;

internal static class FilingCandidateFactory
{
    public static FilingCandidate Create(
        BowlerId? bowlerId = null,
        bool isAtOrOverThreshold = true,
        bool isLeftOut = false,
        bool hasSsnOnFile = true,
        TinStatus? tinStatus = null,
        bool tinPairChanged = false,
        RecipientNameFormat? name = null,
        Address? address = null,
        bool noAddress = false,
        bool addressCannotBeVerified = false,
        string? email = TaxReturnDraftInputFactory.ValidEmail,
        decimal? amount = null,
        string? ssnHash = null,
        bool sharesSsn = false)
        => new()
        {
            BowlerId = bowlerId ?? BowlerId.New(),
            IsAtOrOverThreshold = isAtOrOverThreshold,
            IsLeftOut = isLeftOut,
            HasSsnOnFile = hasSsnOnFile,
            TinStatus = tinStatus ?? TinStatus.Verified,
            TinPairChanged = tinPairChanged,
            Name = name ?? RecipientNameFormat.Formatted(RecipientNameFactory.Create()),
            Address = noAddress ? null : address ?? AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates),
            AddressCannotBeVerified = addressCannotBeVerified,
            Email = email,
            Earnings = YearlyEarningsTotalFactory.Create(amount ?? ReturnAmountsFactory.ValidPrizeMoney, 0m),
            SsnHash = hasSsnOnFile ? ssnHash ?? BowlerTaxProfileFactory.ValidSsnHash : null,
            SharesSsn = sharesSsn,
        };

    public static IReadOnlyCollection<FilingCandidate> Bogus(int count, int? seed = null)
    {
        var faker = SeededFaker.Create(seed);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            new BowlerId(Ulid.BogusString(faker)), amount: faker.Random.Int(2_000, 9_000)))];
    }
}
