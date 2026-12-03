using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.Bowlers.GetBowlerAddress;

/// <summary>One living bowler's address, for staff.</summary>
public sealed record BowlerAddressResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public required string BowlerName { get; init; }

    /// <summary>The bowler's USBC ID, when known.</summary>
    /// <example>1234-5678</example>
    public string? UsbcId { get; init; }

    /// <summary>Street line; null when there is no address.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public string? Street { get; init; }

    /// <summary>Unit.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public string? City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public string? Region { get; init; }

    /// <summary>Country code, US or CA; null when there is no address.</summary>
    /// <example>US</example>
    [OpenApiSmartEnum("Country")]
    [PrivateData]
    public string? Country { get; init; }

    /// <summary>ZIP or postal code.</summary>
    /// <example>01801</example>
    [PrivateData]
    public string? PostalCode { get; init; }

    /// <summary>Latitude; present only on a verified address.</summary>
    /// <example>42.4793</example>
    [PrivateData]
    public double? Latitude { get; init; }

    /// <summary>Longitude; present only on a verified address.</summary>
    /// <example>-71.1523</example>
    [PrivateData]
    public double? Longitude { get; init; }

    /// <summary>Whether staff marked the address as impossible to verify.</summary>
    /// <example>false</example>
    public required bool CannotBeVerified { get; init; }

    /// <summary>The state of an outstanding send to the management software; null when nothing is outstanding.</summary>
    /// <example>Failed</example>
    [OpenApiSmartEnum("SoftwareAddressStatus")]
    public string? SoftwareSendStatus { get; init; }

    /// <summary>When the send status was set.</summary>
    /// <example>2026-12-02T15:00:00+00:00</example>
    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    /// <summary>Whether the address counts as not sent.</summary>
    /// <example>true</example>
    public required bool IsNotSent { get; init; }

    /// <summary>Whether staff may send the address again now.</summary>
    /// <example>true</example>
    public required bool CanRetrySend { get; init; }

    /// <summary>False when the bowler has no record in the management software, so nothing can be sent.</summary>
    /// <example>true</example>
    public required bool IsInSoftware { get; init; }

    /// <summary>Send this back when saving.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }
}
