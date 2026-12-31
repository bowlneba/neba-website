namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>One side prize to save.</summary>
public sealed record SidePrizeInput
{
    /// <summary>What the prize is for.</summary>
    /// <example>2</example>
    public required int Kind { get; init; }

    /// <summary>Why a ball was given; null for cash.</summary>
    /// <example>1</example>
    public int? BallReason { get; init; }

    /// <summary>Who won it.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>The cash; null for a ball and for a high side cut winner.</summary>
    /// <example>75</example>
    public decimal? Amount { get; init; }

    /// <summary>Whether the money went to SMART.</summary>
    /// <example>false</example>
    public bool IsScholarship { get; init; }
}
