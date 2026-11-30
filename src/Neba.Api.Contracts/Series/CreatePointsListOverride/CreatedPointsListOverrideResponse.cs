namespace Neba.Api.Contracts.Series.CreatePointsListOverride;

/// <summary>Created point list override response.</summary>
public sealed record CreatedPointsListOverrideResponse
{
    /// <summary>The override id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIO</example>
    public required string OverrideId { get; init; }

    /// <summary>The Version after the write.</summary>
    /// <example>4</example>
    public required int Version { get; init; }
}