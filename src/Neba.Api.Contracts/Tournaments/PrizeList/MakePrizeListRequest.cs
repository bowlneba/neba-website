namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>Makes a tournament's printed prize lists.</summary>
public sealed record MakePrizeListRequest
{
    /// <summary>The tournament, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string TournamentId { get; init; }
}
