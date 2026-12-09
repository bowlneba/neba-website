using System.Data;

using Dapper;

using Neba.Api.Discord;
using Neba.Api.Legacy.Bowlers;

namespace Neba.Api.Legacy.Sync;

/// <summary>
/// Imports the SSNs of bowlers the Software changed in the window, catching per-bowler calls that never landed.
/// </summary>
internal sealed class BowlerSsnWeeklySyncJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    IManualInterventionNotifier manualInterventionNotifier)
{
    // After the bowler step (at once) and the membership step (15 minutes), which both create bowlers.
    public static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(30);

    public async Task SyncAsync(DateTime since, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        const string sql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Audit_UpdatedTimestamp >= @Since
                AND SSN IS NOT NULL
            ORDER BY
                Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var rows = (await legacyConnection.QueryAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(sql, new { Since = since }, cancellationToken: ct))).ToList();
#pragma warning restore DAP005

        // The import logs the summary.
        var result = await import.ImportAsync(rows, dryRun: false, ct);

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }
    }
}
