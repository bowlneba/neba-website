using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListSideCuts;

internal sealed record SideCutProfileDto
{
    public required string? Gender { get; init; }

    public required int? MinimumAge { get; init; }

    public required int? MaximumAge { get; init; }

    public required IReadOnlyCollection<SideCutId> SideCutIds { get; init; }
}