namespace Neba.Api.Contracts.Series.CreatePointsListOverride;

/// <summary>Create point list override input.</summary>
public sealed record CreatePointsListOverrideInput
{
    /// <summary>The kind value: see <see cref="OverrideKindValues"/>.</summary>
    /// <example>1</example>
    public required int Kind { get; init; }

    /// <summary>The bowler id.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIN</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's points. Required to add a bowler, left out to clear one.</summary>
    /// <example>412</example>
    public int? Points { get; init; }

    /// <summary>Why, up to 500 characters.</summary>
    /// <example>From the printed point list.</example>
    public required string Reason { get; init; }

    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }
}