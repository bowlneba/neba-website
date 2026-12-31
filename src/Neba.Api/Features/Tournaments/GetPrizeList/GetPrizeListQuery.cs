using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetPrizeList;

internal sealed record GetPrizeListQuery : IQuery<ErrorOr<PrizeListDto>>
{
    public required TournamentId TournamentId { get; init; }
}
