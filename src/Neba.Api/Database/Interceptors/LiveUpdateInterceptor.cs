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
            var tournamentIds = await FindTournamentsAsync(context, changes, timeout.Token);

            var payloads = tournamentIds
                .Select(id => new LiveUpdate(id, TournamentChangeKinds.Lanes).ToPayload())
                .ToArray();

            await context.Database.ExecuteSqlAsync(
                $"SELECT pg_notify({LiveUpdate.Channel}, payload) FROM unnest({payloads}) AS payload",
                timeout.Token);
        }
#pragma warning disable CA1031 // The save already succeeded; a lost message must not make it look failed.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogLiveUpdateNotSent(ex);
        }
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
            var tracker = context.ChangeTracker;

            var squadIds = tracker.Entries<Registration>()
                .Where(entry => IsChanged(entry.State))
                .Select(entry => entry.Entity.SquadId)
                .Distinct()
                .ToList();

            // A squad is only ever changed through its tournament, which is then tracked beside it.
            var squadsChanged = tracker.Entries<Squad>().Any(entry => IsChanged(entry.State));

            var tournamentIds = tracker.Entries<Tournament>()
                .Where(entry => squadsChanged || IsChanged(entry.State))
                .Select(entry => entry.Entity.Id)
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
