using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListRegistrations;

internal sealed record SquadSideCutDto
{
    public required SideCutId SideCutId { get; init; }

    public required string Name { get; init; }

    public required string Color { get; init; }

    public required int Priority { get; init; }

    public required int Ratio { get; init; }

    public required int DisplayOrder { get; init; }
}
