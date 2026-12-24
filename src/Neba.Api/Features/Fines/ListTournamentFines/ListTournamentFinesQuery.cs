using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListTournamentFines;

internal sealed record ListTournamentFinesQuery
    : IQuery<ErrorOr<IReadOnlyCollection<BowlerFineDto>>>
{
    public required TournamentId TournamentId { get; init; }
}
