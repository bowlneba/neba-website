using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListTournamentArtifacts;

internal sealed class ListTournamentArtifactsRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;
}
