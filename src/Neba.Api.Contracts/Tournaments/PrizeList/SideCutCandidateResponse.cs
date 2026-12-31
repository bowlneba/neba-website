namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A side cut bowler out of the money.</summary>
public sealed record SideCutCandidateResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>Qualifying total.</summary>
    /// <example>1042</example>
    public required int Total { get; init; }

    /// <summary>The side cut they are in.</summary>
    /// <example>Senior</example>
    public required string SideCutName { get; init; }
}
