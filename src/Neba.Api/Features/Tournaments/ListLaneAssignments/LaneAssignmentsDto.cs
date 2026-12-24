namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed record LaneAssignmentsDto
{
    public required bool HasEnded { get; init; }

    public required IReadOnlyCollection<SquadLaneAssignmentsDto> Squads { get; init; }
}
