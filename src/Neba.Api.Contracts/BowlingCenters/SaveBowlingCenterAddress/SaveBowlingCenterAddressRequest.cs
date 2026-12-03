namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

/// <summary>Saves a picked match as a bowling center's address.</summary>
public sealed record SaveBowlingCenterAddressRequest
{
    /// <summary>The center's certification number.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>The address to save.</summary>
    public required SaveBowlingCenterAddressInput Address { get; init; }
}
