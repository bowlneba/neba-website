namespace Neba.Api.Contracts.Series.GetSeriesAdvancement;

/// <summary>A bowler's place in the Series field.</summary>
public sealed record FieldEntryResponse
{
    /// <summary>The bowler id.</summary>
    public required string BowlerId { get; init; }

    /// <summary>The bowler name.</summary>
    public required string BowlerName { get; init; }

    /// <summary>The Series tournament the bowler came from.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIL</example>
    public required string SourceStageId { get; init; }

    /// <summary>The place in the source tournament.</summary>
    public int? Place { get; init; }

    /// <summary>True when an override put the bowler in the field.</summary>
    public required bool ViaOverride { get; init; }
}