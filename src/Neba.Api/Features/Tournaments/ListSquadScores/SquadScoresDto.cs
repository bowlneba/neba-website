namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed record SquadScoresDto
{
    public required IReadOnlyCollection<SquadStandingsDto> Squads { get; init; }
}