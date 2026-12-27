namespace Neba.Api.Contracts.Tournaments.ListSquadScores;

/// <summary>A tournament's squad scores.</summary>
public sealed record SquadScoresResponse
{
    /// <summary>The squads in the order they bowl; empty for a tournament that shows none.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<SquadStandingsResponse> Squads { get; init; }
}