using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.SavePrizeList;

internal sealed class SavePrizeListCommandHandler(
    AppDbContext appDbContext,
    PrizeListReader reader,
    IKeyedLockProvider locks,
    IFusionCache cache,
    TimeProvider timeProvider)
    : ICommandHandler<SavePrizeListCommand, Updated>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<Updated>> HandleAsync(SavePrizeListCommand command, CancellationToken cancellationToken)
    {
        using var held = await locks.TryAcquireAsync(
            PrizeListLock.Key(command.TournamentId), LockWait, cancellationToken);
        if (held is null)
        {
            return TournamentPrizeListErrors.Busy;
        }

        var read = await reader.ReadAsync(command.TournamentId, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        var list = await appDbContext.TournamentPrizeLists
            .Include(l => l.SidePrizes)
            .SingleOrDefaultAsync(l => l.TournamentId == command.TournamentId, cancellationToken);
        if (list is null)
        {
            list = TournamentPrizeList.Create(command.TournamentId);
            appDbContext.TournamentPrizeLists.Add(list);
        }

        var replaced = list.ReplaceSidePrizes(
            command.SidePrizes, command.HighSideCutTotal, read.Value.ToFacts(), timeProvider.GetUtcNow());
        if (replaced.IsError)
        {
            return replaced.Errors;
        }

        Tournament? tournament = null;
        if (command.PlaceMarks.Count > 0)
        {
            var ids = command.PlaceMarks.Select(m => m.BowlerId).ToList();
            tournament = await appDbContext.Tournaments
                .Include(t => t.Results.Where(r => ids.Contains(r.BowlerId)))
                .SingleAsync(t => t.Id == command.TournamentId, cancellationToken);

            // Nothing is saved yet, so one refusal leaves the list and the results as they were.
            foreach (var mark in command.PlaceMarks)
            {
                var set = tournament.SetResultScholarship(
                    mark.BowlerId, mark.IsScholarship,
                    read.Value.Bowlers.GetValueOrDefault(mark.BowlerId)?.DateOfBirth);
                if (set.IsError)
                {
                    return set.Errors;
                }
            }
        }

        await appDbContext.SaveChangesAsync(cancellationToken);

        if (tournament is not null)
        {
            // The season's stats show how much of its prize money was scholarship. The marks are saved, so a cancelled
            // request must not leave the old figures.
            await cache.RemoveByTagAsync(
                CacheDescriptors.Stats.SeasonTag(tournament.SeasonId), token: CancellationToken.None);
        }

        return Result.Updated;
    }
}
