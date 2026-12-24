using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListRegisteredBowlers;

internal sealed record ListRegisteredBowlersQuery
    : IQuery<ErrorOr<IReadOnlyCollection<RegisteredBowlerDto>>>
{
    public required TournamentId TournamentId { get; init; }
}
