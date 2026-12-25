namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

// Wrapped: ErrorOr cannot convert from an interface type.
internal sealed record TournamentSideCutsDto
{
    public required IReadOnlyCollection<TournamentSideCutDto> SideCuts { get; init; }
}
