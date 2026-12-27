using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.SetTournamentSideCuts;

internal sealed class SetTournamentSideCutsCommandHandler(AppDbContext appDbContext, IKeyedLockProvider keyedLocks)
    : ICommandHandler<SetTournamentSideCutsCommand, Updated>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);

    public async Task<ErrorOr<Updated>> HandleAsync(SetTournamentSideCutsCommand command, CancellationToken cancellationToken)
    {
        // Two saves at once would both insert a newly ticked side cut.
        using var held = await keyedLocks.TryAcquireAsync(
            $"tournament-side-cuts:{command.TournamentId}", LockWait, cancellationToken);

        if (held is null)
        {
            return TournamentErrors.SideCutsBusy;
        }

        var tournament = await appDbContext.Tournaments
            .Include(t => t.SideCuts)
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        var activeIds = await appDbContext.SideCuts
            .Where(sideCut => sideCut.Active)
            .Select(sideCut => sideCut.Id)
            .ToListAsync(cancellationToken);

        if (command.SideCuts.Any(setting => !activeIds.Contains(setting.SideCutId)))
        {
            return TournamentErrors.SideCutUnknown;
        }

        var result = tournament.SetSideCuts(command.SideCuts);
        if (result.IsError)
        {
            return result.Errors;
        }

        await appDbContext.SaveChangesAsync(cancellationToken);

        return Result.Updated;
    }
}