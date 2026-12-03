using Neba.Api.Contacts;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed record BowlingCenterRecordDto
{
    public required string CertificationNumber { get; init; }

    public required string Name { get; init; }

    public required string Status { get; init; }

    public required AddressDto Address { get; init; }

    public required IReadOnlyCollection<PhoneNumberDto> PhoneNumbers { get; init; }

    public string? EmailAddress { get; init; }

    public string? Website { get; init; }

    public required IReadOnlyCollection<BowlingCenterRecordLaneRangeDto> LaneRanges { get; init; }

    public required uint Version { get; init; }
}
