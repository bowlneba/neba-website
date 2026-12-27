namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

/// <summary>The whole set of lane ranges.</summary>
public sealed record SaveBowlingCenterLanesInput
{
    /// <summary>The version read with the center.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>Every range the center has after the save.</summary>
    public required IReadOnlyCollection<LaneRangeInput> Ranges { get; init; }
}
