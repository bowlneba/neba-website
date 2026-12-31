using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.MakePrizeList;

internal sealed record MakePrizeListCommand : ICommand<SavedPrizeListCopies>
{
    public required TournamentId TournamentId { get; init; }
}
