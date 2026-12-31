using ErrorOr;

using Neba.Api.Features.Tournaments.PrizeListReports;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.MakePrizeList;

internal sealed class MakePrizeListCommandHandler(PrizeListWriter writer)
    : ICommandHandler<MakePrizeListCommand, SavedPrizeListCopies>
{
    public Task<ErrorOr<SavedPrizeListCopies>> HandleAsync(MakePrizeListCommand command, CancellationToken cancellationToken)
        => writer.MakeAsync(command.TournamentId, cancellationToken);
}
