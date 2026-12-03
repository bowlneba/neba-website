using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.AddressLookups.LookUpAddress;

/// <summary>One possible match.</summary>
public sealed record AddressMatchResponse
{
    /// <summary>The match on one line.</summary>
    /// <example>12 Main St, Woburn, MA 01801</example>
    [PrivateData]
    public required string FormattedAddress { get; init; }

    /// <summary>Street line.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public required string Street { get; init; }

    /// <summary>City.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public required string City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public required string Region { get; init; }

    /// <summary>ZIP or postal code.</summary>
    /// <example>01801</example>
    [PrivateData]
    public required string PostalCode { get; init; }

    /// <summary>Country code.</summary>
    /// <example>US</example>
    [PrivateData]
    public required string Country { get; init; }

    /// <summary>Latitude.</summary>
    /// <example>42.4793</example>
    [PrivateData]
    public required double Latitude { get; init; }

    /// <summary>Longitude.</summary>
    /// <example>-71.1523</example>
    [PrivateData]
    public required double Longitude { get; init; }

    /// <summary>The map service's confidence.</summary>
    /// <example>High</example>
    public required string Confidence { get; init; }

    /// <summary>Whether only part of the address was found.</summary>
    /// <example>false</example>
    public required bool IsPartial { get; init; }

    /// <summary>Whether this match may be saved.</summary>
    /// <example>true</example>
    public required bool CanBeSelected { get; init; }

    /// <summary>Send this back to save the match. Null when it cannot be selected. Good for one hour.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public string? MatchToken { get; init; }
}
