using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;

/// <summary>The picked match and unit.</summary>
public sealed record SaveBowlingCenterAddressInput
{
    /// <summary>The version read with the center.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>The token of the picked match.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public required string MatchToken { get; init; }

    /// <summary>Unit.</summary>
    /// <example>2B</example>
    [PrivateData]
    public string? Unit { get; init; }
}
