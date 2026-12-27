using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListSquadScores;

internal sealed class ListSquadScoresRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}