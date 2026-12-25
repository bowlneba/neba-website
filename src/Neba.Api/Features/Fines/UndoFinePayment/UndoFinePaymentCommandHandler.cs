using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.UndoFinePayment;

internal sealed class UndoFinePaymentCommandHandler(
    AppDbContext appDbContext,
    ILogger<UndoFinePaymentCommandHandler> logger)
    : ICommandHandler<UndoFinePaymentCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        UndoFinePaymentCommand command, CancellationToken cancellationToken)
    {
        var fine = await appDbContext.BowlerFines.SingleOrDefaultAsync(f => f.Id == command.FineId, cancellationToken);
        if (fine is null)
        {
            return BowlerFineErrors.NotFound(command.FineId);
        }

        if (fine.Version != command.Version)
        {
            return BowlerFineErrors.ConcurrentChange;
        }

        // Accepted gap: a tournament can complete between reading its status and saving. No lock is taken.
        var paidTournamentStatus = fine.PaidTournamentId is { } paidId
            ? await appDbContext.Tournaments
                .Where(tournament => tournament.Id == paidId)
                .Select(tournament => tournament.Status)
                .SingleAsync(cancellationToken)
            : null;

        var changed = fine.UndoPayment(paidTournamentStatus);

        if (changed.IsError)
        {
            return changed.Errors;
        }

        var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
        return saved.IsError ? saved.Errors : Result.Updated;
    }
}