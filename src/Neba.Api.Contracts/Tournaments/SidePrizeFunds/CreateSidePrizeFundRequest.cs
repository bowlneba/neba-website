namespace Neba.Api.Contracts.Tournaments.SidePrizeFunds;

/// <summary>Adds a side prize fund to a tournament.</summary>
public sealed record CreateSidePrizeFundRequest
{
    /// <summary>The tournament, from the route.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string TournamentId { get; init; }

    /// <summary>The fund.</summary>
    public required SidePrizeFundInput Fund { get; init; }
}
