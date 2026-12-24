using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed record SquadDto
{
    public required SquadId Id { get; init; }

    public required DateTimeOffset StartsAt { get; init; }
}
