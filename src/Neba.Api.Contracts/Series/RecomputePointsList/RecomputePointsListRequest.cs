namespace Neba.Api.Contracts.Series.RecomputePointsList;

/// <summary>Recompute point list request.</summary>
public sealed record RecomputePointsListRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string Id { get; init; }

    /// <summary>The recomputation.</summary>
    public required RecomputePointsListInput Recomputation { get; init; }
}