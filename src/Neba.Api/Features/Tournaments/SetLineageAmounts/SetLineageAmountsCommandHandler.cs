using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;
using Neba.Api.BackgroundJobs;

namespace Neba.Api.Features.Tournaments.SetLineageAmounts;

internal sealed class SetLineageAmountsCommandHandler(
    AppDbContext appDbContext, LineageReader reader, IKeyedLockProvider keyedLocks)
    : ICommandHandler<SetLineageAmountsCommand, Updated>
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public async Task<ErrorOr<Updated>> HandleAsync(
        SetLineageAmountsCommand command, CancellationToken cancellationToken)
    {
        using var held = await keyedLocks.TryAcquireAsync(
            LineageLock.Key(command.TournamentId), LockWait, cancellationToken);
        if (held is null)
        {
            return TournamentLineageErrors.Busy;
        }

        var lineage = await appDbContext.TournamentLineages
            .SingleOrDefaultAsync(l => l.TournamentId == command.TournamentId, cancellationToken);

        // Read without the typed number: this asks whether one may be typed at all.
        var read = await reader.ReadAsync(command.TournamentId, typedFinalsGames: null, cancellationToken);
        if (read.IsError)
        {
            return read.Errors;
        }

        if (lineage is null)
        {
            lineage = TournamentLineage.Create(command.TournamentId);
            appDbContext.TournamentLineages.Add(lineage);
        }

        var set = lineage.SetAmounts(
            command.LineageRate, command.TrophyDonation, command.TypedFinalsGames,
            read.Value.Games.CanTypeFinalsGames);
        if (set.IsError)
        {
            return set.Errors;
        }

        await appDbContext.SaveChangesAsync(cancellationToken);

        return Result.Updated;
    }
}
