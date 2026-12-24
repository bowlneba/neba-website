using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed record SquadLaneAssignmentsDto
{
    public required SquadId SquadId { get; init; }

    public required DateTimeOffset StartsAt { get; init; }

    public required IReadOnlyCollection<LaneAssignmentDto> Bowlers { get; init; }
}
