namespace Neba.Api.Features.Tournaments.GetTournament;

/// <summary>A fund winner.</summary>
public sealed record TournamentSidePrizeFundWinnerDto
{
    /// <summary>The bowler.</summary>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    public required string Name { get; init; }

    /// <summary>The place.</summary>
    public required int Place { get; init; }

    /// <summary>The money.</summary>
    public required decimal Amount { get; init; }
}
