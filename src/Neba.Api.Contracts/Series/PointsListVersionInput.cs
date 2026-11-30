namespace Neba.Api.Contracts.Series;

/// <summary>A point list write that carries only the Version.</summary>
public sealed record PointsListVersionInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }
}