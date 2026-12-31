namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A bowler a prize can go to.</summary>
public sealed record PrizeBowlerResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>The display name.</summary>
    /// <example>Alex Smith</example>
    public required string Name { get; init; }

    /// <summary>Whether their money can go to SMART.</summary>
    /// <example>false</example>
    public required bool MayTakeScholarship { get; init; }

    /// <summary>Best qualifying total, when there is one.</summary>
    /// <example>1105</example>
    public int? QualifyingTotal { get; init; }

    /// <summary>True for a saved winner the tournament's records no longer support.</summary>
    /// <example>false</example>
    public required bool IsRemoved { get; init; }
}
