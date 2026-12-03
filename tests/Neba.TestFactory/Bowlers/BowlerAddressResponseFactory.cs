using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerAddressResponseFactory
{
    public const bool ValidCannotBeVerified = false;
    public const bool ValidIsNotSent = false;
    public const bool ValidCanRetrySend = false;
    public const bool ValidIsInSoftware = true;
    public const uint ValidVersion = 1234;

    // Defaults to a verified US address. For unverified or no address, null the fields with `with`.
    public static BowlerAddressResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? usbcId = null,
        string? street = null,
        string? unit = null,
        string? city = null,
        string? region = null,
        Country? country = null,
        string? postalCode = null,
        double? latitude = null,
        double? longitude = null,
        bool? cannotBeVerified = null,
        SoftwareAddressStatus? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null,
        bool? canRetrySend = null,
        bool? isInSoftware = null,
        uint? version = null)
        => new()
        {
            BowlerId = (bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? BowlerAddressListItemResponseFactory.ValidBowlerName,
            UsbcId = usbcId,
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = (country ?? Neba.Api.Contacts.Domain.Country.UnitedStates).Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            CannotBeVerified = cannotBeVerified ?? ValidCannotBeVerified,
            SoftwareSendStatus = softwareSendStatus?.Name,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? ValidIsNotSent,
            CanRetrySend = canRetrySend ?? ValidCanRetrySend,
            IsInSoftware = isInSoftware ?? ValidIsInSoftware,
            Version = version ?? ValidVersion
        };

    internal static IReadOnlyCollection<BowlerAddressResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            street: faker.Address.StreetAddress(),
            city: faker.Address.City(),
            region: faker.PickRandom(UsState.List.ToArray()).Value,
            postalCode: faker.Address.ZipCode(),
            latitude: faker.Address.Latitude(),
            longitude: faker.Address.Longitude(),
            version: faker.Random.UInt(1)))];
    }

    public static IReadOnlyCollection<BowlerAddressResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}