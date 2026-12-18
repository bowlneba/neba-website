using System.Data;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Tournaments.Complete;

// TEMPORARY: remove when registrations move to the website.
// Copies a Baker's paid check-in count from the Software onto the website tournament, so the 1099-NEC pay page
// never queries the Software. Reads one count, never bowler data. Idempotent: it overwrites the stored count, so
// a re-run after a late check-in updates it. Chained from CompleteTournamentSyncJob for a Baker, and re-run
// through /tournaments/entry-count/sync for Bakers completed before deploy and for Truncated ones.
internal sealed class SyncPaidEntryCountJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    TimeProvider timeProvider,
    ILogger<SyncPaidEntryCountJob> logger)
{
    public async Task SyncAsync(int legacyTournamentId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var tournament = await db.Set<Tournament>()
            .SingleOrDefaultAsync(t => t.LegacyId == legacyTournamentId, ct);

        if (tournament is null)
        {
            logger.LogLegacyTournamentNotSyncedForPaidEntryCount(legacyTournamentId);
            return;
        }

        // A Baker is the only format without squad scores. Anything else counts from squad scores.
        if (tournament.TournamentType != TournamentType.Baker)
        {
            logger.LogLegacyPaidEntryCountSkippedNotBaker(legacyTournamentId);
            return;
        }

        // Check-ins keep arriving until the Baker is held; a count taken now would look final and not be.
        if (tournament.Status == TournamentStatus.Scheduled)
        {
            logger.LogLegacyPaidEntryCountSkippedNotFinished(legacyTournamentId);
            return;
        }

        var count = await CountPaidCheckInsAsync(legacyTournamentId, ct);

        var recorded = tournament.RecordPaidEntryCount(count, timeProvider.GetUtcNow());
        if (recorded.IsError)
        {
            logger.LogLegacyPaidEntryCountRefused(legacyTournamentId, recorded.FirstError.Code);
            return;
        }

        await db.SaveChangesAsync(ct);

        logger.LogLegacyPaidEntryCountRecorded(legacyTournamentId, count);
    }

    // One row per paid check-in on the Baker's squads (a bowler checked in to two squads is two), not distinct pairs.
    // Zero is a real, final count. The join shape copies NewTournament.SyncSquadsAsync.
#pragma warning disable DAP005
    private async Task<int> CountPaidCheckInsAsync(int legacyTournamentId, CancellationToken ct)
        => await legacyConnection.QuerySingleAsync<int>(
            new CommandDefinition(
                """
                SELECT COUNT(*)
                FROM
                    CheckIns c
                INNER JOIN Squads s ON s.Id = c.SquadId
                LEFT JOIN Squads_SinglesSquad ss ON ss.Id = s.Id
                LEFT JOIN Squads_TeamSquad ts ON ts.Id = s.Id
                WHERE
                    c.Paid = 1
                    AND COALESCE(ss.TournamentId, ts.TournamentId) = @TournamentId
                """,
                new { TournamentId = legacyTournamentId },
                cancellationToken: ct));
#pragma warning restore DAP005
}
