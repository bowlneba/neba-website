using FastEndpoints;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed class ListLaneAssignmentsRequest
{
    [BindFrom("id")]
    public required string TournamentId { get; set; }
}
