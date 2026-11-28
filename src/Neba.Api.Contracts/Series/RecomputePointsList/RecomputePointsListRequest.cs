using Neba.Api.Contracts.Series.RecomputeSeriesAdvancement;

namespace Neba.Api.Contracts.Series.RecomputePointsList;

/// <summary>Recompute point list request.</summary>
public sealed record RecomputePointsListRequest
{
    /// <summary>The series id.</summary>
    public required string Id { get; init; }

    /// <summary>The recomputation.</summary>
    public required RecomputeSeriesAdvancementInput Recomputation { get; init; }
}
