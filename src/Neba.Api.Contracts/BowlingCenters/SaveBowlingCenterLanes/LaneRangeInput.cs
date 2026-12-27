namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

/// <summary>A run of lanes with one pin fall type.</summary>
public sealed record LaneRangeInput
{
    /// <summary>First lane.</summary>
    /// <example>1</example>
    public required int StartLane { get; init; }

    /// <summary>Last lane.</summary>
    /// <example>24</example>
    public required int EndLane { get; init; }

    // No [OpenApiSmartEnum]: it lists names, and this takes the value.
    /// <summary>Pin fall type value: FF (free fall) or SP (string pin).</summary>
    /// <example>FF</example>
    public required string PinFallType { get; init; }
}
