namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed record GetSquadScoresDto
{
    /// <summary>Null when the tournament shows no squad scores.</summary>
    public required SquadStandingsDto? Standings { get; init; }
}
