using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

/// <summary>A run of lanes with one pin fall type.</summary>
public sealed record BowlingCenterRecordLaneRangeResponse
{
    /// <summary>First lane.</summary>
    /// <example>1</example>
    public required int StartLane { get; init; }

    /// <summary>Last lane.</summary>
    /// <example>24</example>
    public required int EndLane { get; init; }

    /// <summary>Pin fall type name.</summary>
    /// <example>Free Fall</example>
    [OpenApiSmartEnum("PinFallType")]
    public required string PinFallType { get; init; }
}
