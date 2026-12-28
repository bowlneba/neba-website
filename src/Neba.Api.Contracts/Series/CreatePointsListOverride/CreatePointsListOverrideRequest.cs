namespace Neba.Api.Contracts.Series.CreatePointsListOverride;

/// <summary>Create point list override request.</summary>
public sealed record CreatePointsListOverrideRequest
{
    /// <summary>The series id.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string Id { get; init; }

    /// <summary>The override.</summary>
    public required CreatePointsListOverrideInput PointsListOverride { get; init; }
}