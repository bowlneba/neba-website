using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.AddressLookups.LookUpAddress;

/// <summary>The address to look up.</summary>
public sealed record LookUpAddressRequest
{
    /// <summary>Street line, without the unit.</summary>
    /// <example>12 Main St</example>
    [PrivateData]
    public required string Street { get; init; }

    /// <summary>Unit. Returned as sent; never sent to the map service.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>City. Required when there is no postal code.</summary>
    /// <example>Woburn</example>
    [PrivateData]
    public string? City { get; init; }

    /// <summary>State or province code.</summary>
    /// <example>MA</example>
    [PrivateData]
    public required string Region { get; init; }

    /// <summary>ZIP or postal code. Required when there is no city.</summary>
    /// <example>01801</example>
    [PrivateData]
    public string? PostalCode { get; init; }

    /// <summary>Country code, US or CA.</summary>
    /// <example>US</example>
    [PrivateData]
    public required string Country { get; init; }
}
