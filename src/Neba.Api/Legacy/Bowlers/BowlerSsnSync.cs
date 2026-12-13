using System.Data;

using Dapper;

using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Imports one bowler's SSN from the Software. Queued after the bowler saves (new, update and membership jobs), so a
/// Key Vault or Software outage retries without touching the bowler. Arguments are ids only.
/// </summary>
internal sealed class BowlerSsnSyncJob(
    IDbConnection legacyConnection,
    LegacyBowlerSsnImport import,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerSsnSyncJob> logger,
    TinDifferenceAlerts differenceAlerts)
{
    public async Task SyncAsync(int legacyBowlerId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        const string sql = $"""
            SELECT
                {LegacyBowlerSsnRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerSsnRow>(
            new CommandDefinition(sql, new { Id = legacyBowlerId }, cancellationToken: ct));
#pragma warning restore DAP005

        if (row is null)
        {
            logger.LogLegacyBowlerNotFoundForSsn(legacyBowlerId);
            return;
        }

        var result = await import.ImportAsync([row], ct);

        if (LegacyBowlerSsnAlerts.Create(result) is { } alert)
        {
            await manualInterventionNotifier.NotifyAsync(alert, ct);
        }

        await differenceAlerts.SendOwedAsync(ct);
    }
}

internal static partial class BowlerSsnSyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No bowler found in neba-fwk for legacy id {LegacyBowlerId}; skipping SSN sync.")]
    public static partial void LogLegacyBowlerNotFoundForSsn(this ILogger<BowlerSsnSyncJob> logger, int legacyBowlerId);
}