using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Bowlers.SaveBowlerAddress;

/// <summary>An address as staff typed it.</summary>
public sealed record TypedAddressInput
{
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

    /// <summary>Country code, US or CA.</summary>
    /// <example>US</example>
    [PrivateData]
    public required string Country { get; init; }

    /// <summary>ZIP or postal code.</summary>
    /// <example>01801</example>
    [PrivateData]
    public required string PostalCode { get; init; }
}
