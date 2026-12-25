using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed record SideCutsDto
{
    public required IReadOnlyCollection<SideCutDto> SideCuts { get; init; }

    public required IReadOnlyList<SideCutProfile> Profiles { get; init; }
}
