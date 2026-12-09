using System.ComponentModel;
using System.Data;

using Dapper;

using Hangfire;

using Neba.Api.Discord;
using Neba.Api.Identity;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Imports every SSN the Software holds. Staff start it from the dashboard (Trigger now); it never fires on its own.
/// Safe to repeat: unchanged values make no Key Vault call. Deleted with Legacy/ at Software sunset, which then needs
/// a RemoveRecurring call for both ids.
/// </summary>
internal sealed class BowlerSsnBackfillJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerSsnBackfillJob> logger)
{
    // Two ids because a recurring job stores fixed arguments.
    public const string DryRunRecurringJobId = "legacy-ssn-backfill-dry-run";
    public const string RecurringJobId = "legacy-ssn-backfill";

    // Audit actor when DashboardTriggerActorFilter knew no user (for example, a job started outside the dashboard).
    public const string FallbackActorId = "ssn-backfill";

    [DisableConcurrentExecution(10 * 60)]
    [DisplayName("SSN backfill (dry run: {0})")]
    public async Task RunAsync(bool dryRun, CancellationToken ct)
    {
        // DashboardTriggerActorFilter has set the person who clicked Trigger now; keep it.
        using var _ = AmbientActorContext.ActorId is null ? AmbientActorContext.SetActor(FallbackActorId) : null;

        const string sql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                SSN IS NOT NULL
            ORDER BY
                Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var rows = (await legacyConnection.QueryAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(sql, cancellationToken: ct))).ToList();
#pragma warning restore DAP005

        logger.LogSsnBackfillStarted(dryRun, rows.Count, AmbientActorContext.ActorId ?? FallbackActorId);

        var result = dryRun
            ? await import.PreviewAsync(rows, ct)
            : await import.ImportAsync(rows, ct);

        // The full lists go to the job console; the Discord alert truncates.
        foreach (var problem in result.Problems.Keys.Order())
        {
            var lines = LegacyBowlerSsnAlerts.Lines(result, problem);

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogSsnBackfillProblem(problem, lines.Count, string.Join(", ", lines));
            }
        }

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }
    }
}

internal static partial class BowlerSsnBackfillJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN backfill started by {ActorId} (dry run: {DryRun}): {RowCount} Software rows with an SSN.")]
    public static partial void LogSsnBackfillStarted(this ILogger<BowlerSsnBackfillJob> logger, bool dryRun, int rowCount, string actorId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "SSN backfill: {Count} legacy bowlers with {Problem}: {LegacyBowlerIds}.")]
    public static partial void LogSsnBackfillProblem(this ILogger<BowlerSsnBackfillJob> logger, LegacyBowlerSsnProblem problem, int count, string legacyBowlerIds);
}