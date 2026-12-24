namespace Neba.Api.Features.Tournaments.ListLaneAssignments;

internal sealed record LaneAssignmentDto
{
    public required int LaneNumber { get; init; }

    public required string SpotLetter { get; init; }

    public required string BowlerName { get; init; }
}
