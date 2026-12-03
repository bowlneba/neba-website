using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.Bowlers.ListBowlerAddresses;

/// <summary>One bowler on the staff address list.</summary>
public sealed record BowlerAddressListItemResponse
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

    /// <summary>The city of the address.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public string? City { get; init; }

    /// <summary>The state or province code of the address.</summary>
    /// <example>MA</example>
    [PrivateData]
    public string? Region { get; init; }

    /// <summary>The state of an outstanding send to the management software; null when nothing is outstanding.</summary>
    /// <example>Failed</example>
    [OpenApiSmartEnum("SoftwareAddressStatus")]
    public string? SoftwareSendStatus { get; init; }

    /// <summary>When the send status was set.</summary>
    /// <example>2026-12-02T15:00:00+00:00</example>
    public DateTimeOffset? SoftwareSendStatusAt { get; init; }

    /// <summary>Whether the address counts as not sent to the management software.</summary>
    /// <example>true</example>
    public required bool IsNotSent { get; init; }
}
