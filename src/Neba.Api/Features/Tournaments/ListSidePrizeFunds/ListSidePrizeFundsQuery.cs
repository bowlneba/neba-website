using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.ListSidePrizeFunds;

internal sealed record ListSidePrizeFundsQuery : IQuery<ErrorOr<SidePrizeFundsDto>>
{
    public required TournamentId TournamentId { get; init; }
}
