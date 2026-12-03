using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Features.Bowlers;

// One living bowler for each address state, plus a deceased one. The last name says which.
internal static class BowlerAddressSeed
{
    public static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);

    public static readonly IReadOnlyList<string> Living =
    [
        "Unverified", "NoAddress", "RegionOnly", "Marked", "Verified", "Canadian",
        "Failed", "TooLong", "Changed", "StalePending", "FreshPending"
    ];

    private static Address VerifiedAddress => AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);

    private static Bowler Sending(string lastName, int legacyId, SoftwareAddressStatus status, DateTimeOffset statusAt)
        => BowlerFactory.Create(
            name: NameFactory.Create(lastName: lastName),
            legacyId: legacyId,
            softwareAddressStatus: status,
            softwareAddressStatusAt: statusAt);

    private static Bowler Named(string lastName, Address? address = null, bool cannotBeVerified = false, bool isDeceased = false)
        => BowlerFactory.Create(
            name: NameFactory.Create(lastName: lastName),
            address: address,
            addressCannotBeVerified: cannotBeVerified,
            isDeceased: isDeceased);

    public static Bowler[] Create()
        =>
        [
            Named("Unverified", AddressFactory.CreateUsAddress()),
            Named("NoAddress"),
            Named("RegionOnly", AddressFactory.CreateUsAddress().ToRegionOnly()),
            Named("Marked", AddressFactory.CreateUsAddress(), cannotBeVerified: true),
            Named("Verified", VerifiedAddress),
            Named("Canadian", AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates)),
            Sending("Failed", 200_001, SoftwareAddressStatus.Failed, Now),
            Sending("TooLong", 200_002, SoftwareAddressStatus.TooLong, Now),
            Sending("Changed", 200_003, SoftwareAddressStatus.ChangedInSoftware, Now),
            Sending("StalePending", 200_004, SoftwareAddressStatus.Pending, Now - Bowler.PendingSendCutoff - TimeSpan.FromSeconds(1)),
            Sending("FreshPending", 200_005, SoftwareAddressStatus.Pending, Now - Bowler.PendingSendCutoff),
            Named("Deceased", VerifiedAddress, isDeceased: true)
        ];
}
