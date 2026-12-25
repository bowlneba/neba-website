using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed record TournamentSideCutDto
{
    public required SideCutId SideCutId { get; init; }

    public required string Name { get; init; }

    public required int Priority { get; init; }

    public required int Ratio { get; init; }
}