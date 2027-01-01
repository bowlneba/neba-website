namespace Neba.Api.Features.Tournaments.GetTournament;

/// <summary>What one place pays.</summary>
public sealed record TournamentSidePrizeFundPlaceDto
{
    /// <summary>The place.</summary>
    public required int Place { get; init; }

    /// <summary>The money.</summary>
    public required decimal Amount { get; init; }
}
