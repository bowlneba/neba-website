using FastEndpoints;

namespace Neba.Api.Features.Tournaments.PrintSquadScores;

internal sealed class PrintSquadScoresRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("squadId")]
    public required string SquadId { get; set; }
}
