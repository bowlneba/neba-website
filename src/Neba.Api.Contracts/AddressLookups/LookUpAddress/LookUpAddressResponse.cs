using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.AddressLookups.LookUpAddress;

/// <summary>The result of an address lookup.</summary>
public sealed record LookUpAddressResponse
{
    /// <summary>False when the map service could not answer.</summary>
    /// <example>true</example>
    public required bool IsAvailable { get; init; }

    /// <summary>The unit as sent.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }

    /// <summary>Possible matches; empty when none or unavailable.</summary>
    public required IReadOnlyCollection<AddressMatchResponse> Matches { get; init; }
}
