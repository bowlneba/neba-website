using System.Data;

using Dapper;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Legacy.Bowlers;

namespace Neba.Api.Legacy.Sync;

/// <summary>
/// Imports the SSNs of bowlers the Software changed in the window, catching per-bowler calls that never landed, and
/// of every bowler the website has no SSN for. The second group covers a bowler another job created and queued no SSN
/// job for, and a duplicate cleared by fixing the other bowler's record, neither of which changes that bowler's row.
/// Bowlers whose name and SSN the website owns are read too, to record how the Software differs.
/// </summary>
internal sealed class BowlerSsnWeeklySyncJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    BowlerSsnStore store,
    IManualInterventionNotifier manualInterventionNotifier,
    AppDbContext db,
    TinDifferenceAlerts differenceAlerts)
{
    // After the bowler step (at once) and the membership step (15 minutes), which both create bowlers.
    public static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(30);

    public async Task SyncAsync(DateTime since, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var rows = await ReadRowsAsync(since, ct);

        // The import logs the summary.
        var result = await import.ImportAsync(rows, ct);

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }

        await differenceAlerts.SendOwedAsync(ct);
    }

    // One import call over both groups, so a duplicate is found whichever group each bowler is in. The second query
    // reads the whole table and is filtered here: too many ids for an IN list, and a few thousand rows once a week is fine.
    private async Task<List<LegacyBowlerSsnRow>> ReadRowsAsync(DateTime since, CancellationToken ct)
    {
        const string changedSql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Audit_UpdatedTimestamp >= @Since
                AND SSN IS NOT NULL
            """;
        const string allSql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                SSN IS NOT NULL
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var changed = await legacyConnection.QueryAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(changedSql, new { Since = since }, cancellationToken: ct));
        var all = await legacyConnection.QueryAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(allSql, cancellationToken: ct));
#pragma warning restore DAP005

        var withoutSsn = await store.FindLegacyIdsWithoutSsnAsync(ct);

        // Owned SSNs are compared every week, whatever the window, so a difference is not missed.
        var owned = (await db.ListWebsiteOwnedLegacyIdsAsync(ct)).ToHashSet();

        return [.. changed.Concat(all.Where(row => withoutSsn.Contains(row.Id) || owned.Contains(row.Id)))
            .DistinctBy(row => row.Id)
            .OrderBy(row => row.Id)];
    }
}