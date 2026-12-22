using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed record OilPatternTournamentDto
{
    public required TournamentId Id { get; init; }
    public required string Name { get; init; }
    public required string Season { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
}
