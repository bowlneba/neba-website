using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

internal static class BowlerAddressListItemDtoFactory
{
    public static BowlerAddressListItemDto Create(
        BowlerId? id = null,
        Name? name = null,
        string? usbcId = null,
        string? city = null,
        string? region = null,
        string? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null)
        => new()
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            UsbcId = usbcId,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            SoftwareSendStatus = softwareSendStatus,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? (softwareSendStatus is not null && softwareSendStatus != SoftwareAddressStatus.Pending.Name)
        };

    internal static IReadOnlyCollection<BowlerAddressListItemDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        string?[] statuses = [null, SoftwareAddressStatus.Failed.Name, SoftwareAddressStatus.TooLong.Name, SoftwareAddressStatus.ChangedInSoftware.Name];

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: new BowlerId(Ulid.BogusString(faker)),
            name: NameFactory.Create(faker.Name.FirstName(), faker.Name.LastName()),
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            softwareSendStatus: faker.PickRandom(statuses)))];
    }

    public static IReadOnlyCollection<BowlerAddressListItemDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
