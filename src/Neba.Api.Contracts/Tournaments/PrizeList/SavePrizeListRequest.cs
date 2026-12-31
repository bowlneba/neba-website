namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>Saves a tournament's prize list.</summary>
public sealed record SavePrizeListRequest
{
    /// <summary>The tournament, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string TournamentId { get; init; }

    /// <summary>The side prizes and the changed place ticks.</summary>
    public required PrizeListInput PrizeList { get; init; }
}
