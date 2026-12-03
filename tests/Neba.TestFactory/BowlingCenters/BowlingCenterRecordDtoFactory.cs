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
}
