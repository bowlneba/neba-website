namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed record LanePairDto
{
    public required int FirstLane { get; init; }

    public required int? MaxBowlers { get; init; }
}
