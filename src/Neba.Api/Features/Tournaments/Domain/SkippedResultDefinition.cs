using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A Software result row the sync could not record, as the sync describes it.</summary>
public sealed record SkippedResultDefinition
{
    /// <summary>The Software's bowler id. Never a name.</summary>
    public required int LegacyBowlerId { get; init; }

    /// <summary>The website bowler, when the legacy id maps to one; their stored result is removed.</summary>
    public BowlerId? BowlerId { get; init; }

    /// <summary>Why the sync left the row out.</summary>
    public required SkippedResultReason Reason { get; init; }

    /// <summary>How many Software rows the bowler had (more than one only for duplicate rows).</summary>
    public required int RowCount { get; init; }

    /// <summary>The Software's prize money on those rows, summed.</summary>
    public required decimal SoftwarePrizeMoney { get; init; }

    /// <summary>The refusing error's code, for a rejected row only. Never its description.</summary>
    public string? ErrorCode { get; init; }
}
