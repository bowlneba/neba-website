namespace Neba.Api.Contracts.Series.CreatePointsListOverride;

/// <summary>Create point list override input.</summary>
public sealed record CreatePointsListOverrideInput
{
    /// <summary>The kind value: see <see cref="OverrideKindValues"/>.</summary>
    public required int Kind { get; init; }

    /// <summary>The bowler id.</summary>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's points. Required to add a bowler, left out to clear one.</summary>
    public int? Points { get; init; }

    /// <summary>Why, up to 500 characters.</summary>
    public required string Reason { get; init; }

    /// <summary>The Version from the last GET.</summary>
    public required int Version { get; init; }
}
