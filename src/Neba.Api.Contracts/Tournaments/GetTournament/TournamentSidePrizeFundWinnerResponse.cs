namespace Neba.Api.Contracts.Tournaments.GetTournament;

/// <summary>A fund winner.</summary>
public sealed record TournamentSidePrizeFundWinnerResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01JSTX1234567890ABCDEFGH4N</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Dana Ruiz</example>
    public required string Name { get; init; }

    /// <summary>The place.</summary>
    /// <example>1</example>
    public required int Place { get; init; }

    /// <summary>The money.</summary>
    /// <example>600</example>
    public required decimal Amount { get; init; }
}
