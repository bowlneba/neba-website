using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListOutstandingFines;

internal sealed record ListOutstandingFinesQuery
    : IQuery<ErrorOr<IReadOnlyCollection<BowlerFineDto>>>
{
    public required TournamentId TournamentId { get; init; }
}
