using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSquads;

internal sealed record ListSquadsQuery
    : IQuery<ErrorOr<IReadOnlyCollection<SquadDto>>>
{
    public required TournamentId Id { get; init; }
}
