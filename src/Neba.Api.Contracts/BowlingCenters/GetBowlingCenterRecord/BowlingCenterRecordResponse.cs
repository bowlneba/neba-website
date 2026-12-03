using Neba.Api.Contracts.Contact;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

/// <summary>One bowling center, open or not, for staff.</summary>
public sealed record BowlingCenterRecordResponse
{
    /// <summary>The certification number. A value starting with x is an internal placeholder; do not show it.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>Name.</summary>
    /// <example>Example Lanes</example>
    public required string Name { get; init; }

    /// <summary>Status name.</summary>
    /// <example>Open</example>
    [OpenApiSmartEnum("BowlingCenterStatus")]
    public required string Status { get; init; }

    /// <summary>Street line.</summary>
    /// <example>12 Main St</example>
    public required string Street { get; init; }

    /// <summary>Unit.</summary>
    /// <example>2B</example>
    public string? Unit { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    public required string City { get; init; }

    /// <summary>State code.</summary>
    /// <example>MA</example>
    [OpenApiSmartEnum("UsState")]
    public required string Region { get; init; }

    /// <summary>Country code.</summary>
    /// <example>US</example>
    [OpenApiSmartEnum("Country")]
    public required string Country { get; init; }

    /// <summary>ZIP code.</summary>
    /// <example>01801</example>
    public required string PostalCode { get; init; }

    /// <summary>Latitude.</summary>
    /// <example>42.4793</example>
    public required double Latitude { get; init; }

    /// <summary>Longitude.</summary>
    /// <example>-71.1523</example>
    public required double Longitude { get; init; }

    /// <summary>Phone numbers.</summary>
    public required IReadOnlyCollection<PhoneNumberResponse> PhoneNumbers { get; init; }

    /// <summary>Email address.</summary>
    /// <example>info@example.com</example>
    public string? EmailAddress { get; init; }

    /// <summary>Website.</summary>
    /// <example>https://example.com</example>
    public string? Website { get; init; }

    /// <summary>Lane ranges.</summary>
    public required IReadOnlyCollection<BowlingCenterRecordLaneRangeResponse> LaneRanges { get; init; }

    /// <summary>Send this back when saving.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}
