namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed record SideCutsDto
{
    public required IReadOnlyCollection<SideCutDto> SideCuts { get; init; }

    public required IReadOnlyCollection<SideCutProfileDto> Profiles { get; init; }
}