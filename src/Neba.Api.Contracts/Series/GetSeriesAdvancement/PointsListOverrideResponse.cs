namespace Neba.Api.Contracts.Series.GetSeriesAdvancement;

/// <summary>An admin Add or Clear on the Bowler of the Year point list.</summary>
public sealed record PointsListOverrideResponse
{
    /// <summary>The override id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIO</example>
    public required string OverrideId { get; init; }

    /// <summary>The bowler id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIN</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    /// <example>Pat Smith</example>
    public required string BowlerName { get; init; }

    /// <summary>The kind name: Add or Clear.</summary>
    /// <example>Add</example>
    public required string Kind { get; init; }

    /// <summary>The points of an added bowler. Null for a Clear.</summary>
    /// <example>412</example>
    public int? Points { get; init; }

    /// <summary>The reason.</summary>
    /// <example>From the printed point list.</example>
    public required string Reason { get; init; }

    /// <summary>The admin's user id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIP</example>
    public required string CreatedBy { get; init; }

    /// <summary>When the override was made.</summary>
    /// <example>2026-05-18T14:00:00Z</example>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>False when the override no longer takes effect.</summary>
    /// <example>true</example>
    public required bool Applied { get; init; }
}