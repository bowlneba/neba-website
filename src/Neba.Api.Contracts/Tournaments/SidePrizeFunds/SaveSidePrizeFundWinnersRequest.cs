namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>Saves a side prize fund's winners.</summary>
public sealed record SaveSidePrizeFundWinnersRequest
{
    /// <summary>The tournament, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string TournamentId { get; init; }

    /// <summary>The fund, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH2K</example>
    public required string FundId { get; init; }

    /// <summary>Every winner; the list replaces what was saved.</summary>
    public required IReadOnlyCollection<SidePrizeFundWinnerInput> Winners { get; init; }
}
