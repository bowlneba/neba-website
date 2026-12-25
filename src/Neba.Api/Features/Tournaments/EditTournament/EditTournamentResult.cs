namespace Neba.Api.Features.Tournaments.EditTournament;

internal sealed record EditTournamentResult
{
    /// <summary>True when the change to a team type deleted the tournament's side cuts.</summary>
    public required bool SideCutsDeleted { get; init; }
}
