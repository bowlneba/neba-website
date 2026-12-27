using System.Runtime.CompilerServices;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;

namespace Neba.Api.Database.Interceptors;

/// <summary>
/// Tells every copy of the API that a tournament's lanes may have changed, right after the save that changed them.
/// </summary>
/// <remarks>
/// It is a signal, not a domain event: no job runs for it, and a lost one is made up for by the readers, which ask
/// again now and then. It uses the save's own connection, so inside a transaction Postgres sends it on commit.
/// <c>ExecuteUpdate</c>, <c>ExecuteDelete</c> and the synchronous <c>SaveChanges</c> do not pass through here.
/// </remarks>
internal sealed class LiveUpdateInterceptor(ILogger<LiveUpdateInterceptor> logger)
    : SaveChangesInterceptor
{
    // The database's own retries could otherwise hold the caller for the better part of a minute.
    internal static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(2);

    private const string Savepoint = "live_update";

    // One interceptor serves every pooled context, so what a save changed is kept by context
    // (see PooledAuditSaveChangesInterceptor).
    private readonly ConditionalWeakTable<DbContext, Changes> _changes = [];

    // Noted before the save: afterward EF no longer knows what changed, and has let go of what was removed.
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context)
        {
            // Replaces what a failed save left behind.
            _changes.Remove(context);

            var changes = Changes.In(context);

            if (changes.Any)
            {
                _changes.Add(context, changes);
            }
        }

        return ValueTask.FromResult(result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } context && _changes.TryGetValue(context, out var changes))
        {
            _changes.Remove(context);
            await SendAsync(context, changes);
        }

        return result;
    }

    private async Task SendAsync(DbContext context, Changes changes)
    {
        try
        {
            // The save is done, so a caller that gave up must not stop the message. Only the clock does.
            using var timeout = new CancellationTokenSource(SendTimeout);

            // Inside a caller's transaction, a failed statement would leave Postgres refusing to commit. Rolling
            // back to a savepoint undoes only the message. The savepoint is released either way: Postgres keeps
            // each one until the transaction ends, and slows down when there are many.
            var transaction = context.Database.CurrentTransaction;

            if (transaction is not null)
            {
                await transaction.CreateSavepointAsync(Savepoint, timeout.Token);
            }

            try
            {
                await NotifyAsync(context, changes, timeout.Token);

                if (transaction is not null)
                {
                    await transaction.ReleaseSavepointAsync(Savepoint, timeout.Token);
                }
            }
            catch when (transaction is not null)
            {
                // Not the timeout's token: it may be what ran out.
                await transaction.RollbackToSavepointAsync(Savepoint, CancellationToken.None);
                await transaction.ReleaseSavepointAsync(Savepoint, CancellationToken.None);
                throw;
            }
        }
#pragma warning disable CA1031 // The save already succeeded; a lost message must not make it look failed.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogLiveUpdateNotSent(ex);
        }
    }

    private static async Task NotifyAsync(DbContext context, Changes changes, CancellationToken ct)
    {
        var tournamentIds = await FindTournamentsAsync(context, changes, ct);

        var payloads = tournamentIds
            .Select(id => new LiveUpdate(id, TournamentChangeKinds.Lanes).ToPayload())
            .ToArray();

        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_notify({LiveUpdate.Channel}, payload) FROM unnest({payloads}) AS payload",
            ct);
    }

    private static async Task<IReadOnlyCollection<TournamentId>> FindTournamentsAsync(
        DbContext context, Changes changes, CancellationToken ct)
    {
        if (changes.SquadIds.Count == 0)
        {
            return changes.TournamentIds;
        }

        var fromSquads = await context.Set<Tournament>()
            .AsNoTracking()
            .Where(tournament => tournament.Squads.Any(squad => changes.SquadIds.Contains(squad.Id)))
            .Select(tournament => tournament.Id)
            .ToListAsync(ct);

        return [.. changes.TournamentIds.Union(fromSquads)];
    }

    private sealed record Changes(IReadOnlyCollection<TournamentId> TournamentIds, IReadOnlyCollection<SquadId> SquadIds)
    {
        public bool Any => TournamentIds.Count > 0 || SquadIds.Count > 0;

        public static Changes In(DbContext context)
        {
            // Asking for the entries looks for changes, so ask once.
            var entries = context.ChangeTracker.Entries().ToList();

            var squadIds = entries
                .Where(entry => IsChanged(entry.State))
                .Select(entry => entry.Entity)
                .OfType<Registration>()
                .Select(registration => registration.SquadId)
                .Distinct()
                .ToList();

            // Squads and side cuts are only ever changed through their tournament, which is then tracked beside them.
            var childrenChanged = entries.Any(entry => entry.Entity is Squad or TournamentSideCut && IsChanged(entry.State));

            var tournamentIds = entries
                .Where(entry => entry.Entity is Tournament && (childrenChanged || IsChanged(entry.State)))
                .Select(entry => ((Tournament)entry.Entity).Id)
                .ToList();

            return new Changes(tournamentIds, squadIds);
        }

        private static bool IsChanged(EntityState state)
            => state is EntityState.Added or EntityState.Modified or EntityState.Deleted;
    }
}

internal static partial class LiveUpdateInterceptorLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "A live update could not be sent. Open pages catch up on their next check.")]
    public static partial void LogLiveUpdateNotSent(this ILogger<LiveUpdateInterceptor> logger, Exception exception);
}