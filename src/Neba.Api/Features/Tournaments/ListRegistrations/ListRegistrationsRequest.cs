using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed class ListRegistrationsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }

    [BindFrom("squadId")]
    public required string SquadId { get; set; }
}
