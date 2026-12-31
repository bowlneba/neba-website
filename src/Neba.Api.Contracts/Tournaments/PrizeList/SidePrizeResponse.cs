namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>One side prize.</summary>
public sealed record SidePrizeResponse
{
    /// <summary>What the prize is for.</summary>
    /// <example>HighSideCut</example>
    public required string Kind { get; init; }

    /// <summary>Why a ball was given; null for cash.</summary>
    /// <example>FirstOut</example>
    public string? BallReason { get; init; }

    /// <summary>Who won it.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>The cash; null for a ball.</summary>
    /// <example>50</example>
    public decimal? Amount { get; init; }

    /// <summary>Whether the money went to SMART.</summary>
    /// <example>false</example>
    public required bool IsScholarship { get; init; }
}
