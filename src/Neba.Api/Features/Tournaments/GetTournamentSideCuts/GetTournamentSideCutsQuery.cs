using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetTournamentSideCuts;

internal sealed record GetTournamentSideCutsQuery
    : IQuery<ErrorOr<TournamentSideCutsDto>>
{
    public required TournamentId TournamentId { get; init; }
}
