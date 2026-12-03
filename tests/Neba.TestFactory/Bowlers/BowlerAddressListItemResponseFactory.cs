using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerAddressListItemResponseFactory
{
    public const string ValidBowlerName = "Doe, John";

    public static BowlerAddressListItemResponse Create(
        BowlerId? bowlerId = null,
        string? bowlerName = null,
        string? usbcId = null,
        string? city = null,
        string? region = null,
        SoftwareAddressStatus? softwareSendStatus = null,
        DateTimeOffset? softwareSendStatusAt = null,
        bool? isNotSent = null)
        => new()
        {
            BowlerId = (bowlerId ?? Neba.Api.Features.Bowlers.Domain.BowlerId.New()).Value.ToString(),
            BowlerName = bowlerName ?? ValidBowlerName,
            UsbcId = usbcId,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            SoftwareSendStatus = softwareSendStatus?.Name,
            SoftwareSendStatusAt = softwareSendStatusAt
                ?? (softwareSendStatus is null ? null : BowlerFactory.ValidSoftwareAddressStatusAt),
            IsNotSent = isNotSent ?? (softwareSendStatus is not null && softwareSendStatus != SoftwareAddressStatus.Pending)
        };

    internal static IReadOnlyCollection<BowlerAddressListItemResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        SoftwareAddressStatus?[] statuses = [null, SoftwareAddressStatus.Failed, SoftwareAddressStatus.TooLong, SoftwareAddressStatus.ChangedInSoftware];

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            bowlerId: new BowlerId(Ulid.BogusString(faker)),
            bowlerName: $"{faker.Name.LastName()}, {faker.Name.FirstName()}",
            city: faker.Address.City(),
            region: faker.Address.StateAbbr(),
            softwareSendStatus: faker.PickRandom(statuses)))];
    }

    public static IReadOnlyCollection<BowlerAddressListItemResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
