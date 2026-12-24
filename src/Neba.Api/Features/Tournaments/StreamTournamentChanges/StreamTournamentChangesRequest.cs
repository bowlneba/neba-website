using FastEndpoints;

namespace Neba.Api.Features.Tournaments.StreamTournamentChanges;

internal sealed class StreamTournamentChangesRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}
