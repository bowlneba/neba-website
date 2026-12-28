using FastEndpoints;

namespace Neba.Api.Features.Tournaments.GetSquadScores;

internal sealed class GetSquadScoresRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("squadId")]
    public required string SquadId { get; set; }
}
