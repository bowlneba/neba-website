using System.Globalization;

using Neba.Api.Contacts;
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

internal static class BowlingCenterRecordDtoFactory
{
    public const uint ValidVersion = 1234;

    public static BowlingCenterRecordDto Create(
        string? certificationNumber = null,
        string? name = null,
        BowlingCenterStatus? status = null,
        AddressDto? address = null,
        IReadOnlyCollection<PhoneNumberDto>? phoneNumbers = null,
        string? emailAddress = null,
        string? website = null,
        IReadOnlyCollection<BowlingCenterRecordLaneRangeDto>? laneRanges = null,
        uint? version = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name,
            Address = address ?? AddressDtoFactory.Create(
                latitude: AddressFactory.ValidCoordinates.Latitude,
                longitude: AddressFactory.ValidCoordinates.Longitude),
            PhoneNumbers = phoneNumbers ?? [PhoneNumberDtoFactory.Create(type: PhoneNumberType.Work)],
            EmailAddress = emailAddress,
            Website = website,
            LaneRanges = laneRanges ?? [BowlingCenterRecordLaneRangeDtoFactory.Create()],
            Version = version ?? ValidVersion
        };

    internal static IReadOnlyCollection<BowlingCenterRecordDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var certificationNumbers = UniquePool.Create(
            Enumerable.Range(10000, 90000).Select(i => i.ToString(CultureInfo.InvariantCulture)),
            faker.Random.Int());

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            certificationNumber: certificationNumbers.GetNext(),
            name: faker.Company.CompanyName(),
            status: faker.PickRandom(BowlingCenterStatus.List.ToArray()),
            address: AddressDtoFactory.Bogus(1, faker).Single(),
            phoneNumbers: PhoneNumberDtoFactory.Bogus(2, faker),
            emailAddress: faker.Internet.Email(),
            website: faker.Internet.Url(),
            laneRanges: BowlingCenterRecordLaneRangeDtoFactory.Bogus(1, faker),
            version: faker.Random.UInt(1)))];
    }

    public static IReadOnlyCollection<BowlingCenterRecordDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}