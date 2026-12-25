namespace Neba.Api.Contracts.Tournaments.EditTournament;

/// <summary>What an edit did beyond the fields sent.</summary>
public sealed record EditTournamentResponse
{
    /// <summary>True when the change to a team type deleted the tournament's side cuts.</summary>
    /// <example>false</example>
    public required bool SideCutsDeleted { get; init; }
}
