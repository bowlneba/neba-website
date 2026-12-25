using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed record SideCutDto
{
    public required SideCutId Id { get; init; }

    public required string Name { get; init; }

    public required string Color { get; init; }

    public required int DisplayOrder { get; init; }
}
