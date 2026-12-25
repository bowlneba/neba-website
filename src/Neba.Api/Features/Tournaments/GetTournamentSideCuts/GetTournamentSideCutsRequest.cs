namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed record GetTournamentSideCutsRequest
{
    public required string Id { get; init; }
}
