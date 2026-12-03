using Neba.Api.Contacts;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.GetBowlerAddress;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

internal static class BowlerAddressDtoFactory
{
    public const bool ValidCannotBeVerified = false;
    public const bool ValidIsNotSent = false;
    public const bool ValidCanRetrySend = false;
    public const bool ValidIsInSoftware = true;
    public const uint ValidVersion = 1234;

    // For a bowler with no address, use `with { Address = null }`.
    public static BowlerAddressDto Create(
        BowlerId? id = null,
        Name? name = null,
        string? usbcId = null,
        AddressDto? address = null,
        bool? cannotBeVerified = null,
        string? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null,
        bool? canRetrySend = null,
        bool? isInSoftware = null,
        uint? version = null)
        => new()
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            UsbcId = usbcId,
            Address = address ?? AddressDtoFactory.Create(
                latitude: AddressFactory.ValidCoordinates.Latitude,
                longitude: AddressFactory.ValidCoordinates.Longitude),
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            SoftwareSendStatus = softwareSendStatus,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? ValidIsNotSent,
            CanRetrySend = canRetrySend ?? ValidCanRetrySend,
            IsInSoftware = isInSoftware ?? ValidIsInSoftware,
            Version = version ?? ValidVersion
        };

    internal static IReadOnlyCollection<BowlerAddressDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            address: AddressDtoFactory.Bogus(1, faker).Single(),
            version: faker.Random.UInt(1, 100_000)))];
    }

    public static IReadOnlyCollection<BowlerAddressDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
