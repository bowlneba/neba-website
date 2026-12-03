using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.Contact;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.BowlingCenters;

public static class BowlingCenterRecordResponseFactory
{
    public const uint ValidVersion = 1234;

    public static BowlingCenterRecordResponse Create(
        string? certificationNumber = null,
        string? name = null,
        BowlingCenterStatus? status = null,
        string? street = null,
        string? unit = null,
        string? city = null,
        string? region = null,
        string? postalCode = null,
        double? latitude = null,
        double? longitude = null,
        IReadOnlyCollection<PhoneNumberResponse>? phoneNumbers = null,
        string? emailAddress = null,
        string? website = null,
        IReadOnlyCollection<BowlingCenterRecordLaneRangeResponse>? laneRanges = null,
        uint? version = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Name = name ?? BowlingCenterFactory.ValidName,
            Status = (status ?? BowlingCenterFactory.ValidStatus).Name,
            Street = street ?? AddressFactory.ValidStreet,
            Unit = unit,
            City = city ?? AddressFactory.ValidCity,
            Region = region ?? AddressFactory.ValidUsState.Value,
            Country = Neba.Api.Contacts.Domain.Country.UnitedStates.Value,
            PostalCode = postalCode ?? AddressFactory.ValidZipCode,
            Latitude = latitude ?? AddressFactory.ValidCoordinates.Latitude,
            Longitude = longitude ?? AddressFactory.ValidCoordinates.Longitude,
            PhoneNumbers = phoneNumbers ?? [PhoneNumberResponseFactory.Create(type: PhoneNumberType.Work)],
            EmailAddress = emailAddress,
            Website = website,
            LaneRanges = laneRanges ?? [BowlingCenterRecordLaneRangeResponseFactory.Create()],
            Version = version ?? ValidVersion
        };
}
