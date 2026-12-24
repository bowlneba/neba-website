using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed class ListSquadsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}
