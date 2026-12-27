namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

/// <summary>Replaces a bowling center's lane ranges.</summary>
public sealed record SaveBowlingCenterLanesRequest
{
    /// <summary>The center's certification number.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>The lanes to save.</summary>
    public required SaveBowlingCenterLanesInput Lanes { get; init; }
}
