using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;
using Neba.ServiceDefaults.Time;

namespace Neba.Api.Features.Fines.RecordFinePayment;

internal sealed class RecordFinePaymentCommandHandler(
    AppDbContext appDbContext,
    TimeProvider timeProvider,
    ILogger<RecordFinePaymentCommandHandler> logger)
    : ICommandHandler<RecordFinePaymentCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        RecordFinePaymentCommand command, CancellationToken cancellationToken)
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

        FineTournamentFacts? paidAt = null;
        if (command.TournamentId is { } tournamentId)
        {
            paidAt = await appDbContext.ReadFineTournamentAsync(tournamentId, cancellationToken);
            if (paidAt is null)
            {
                return BowlerFineErrors.PaidTournamentNotFound;
            }
        }

        var givenStart = await appDbContext.Tournaments
            .Where(tournament => tournament.Id == fine.GivenTournamentId)
            .Select(tournament => tournament.StartDate)
            .SingleAsync(cancellationToken);

        // Accepted gap: a tournament can complete between reading its status and saving. No lock is taken.
        var changed = fine.RecordPayment(
            command.PaidOn, paidAt, command.SquadId, givenStart, NebaTime.DateOf(timeProvider.GetUtcNow()));

        if (changed.IsError)
        {
            return changed.Errors;
        }

        var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
        return saved.IsError ? saved.Errors : Result.Updated;
    }
}