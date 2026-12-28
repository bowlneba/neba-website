using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.Api.Contracts.Tournaments.GetSquadScores;

/// <summary>One squad's scores and squad cut.</summary>
public sealed record GetSquadScoresResponse
{
    /// <summary>Null when the tournament shows no squad scores.</summary>
    public SquadStandingsResponse? Standings { get; init; }
}
