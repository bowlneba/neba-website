using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Dapper;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Legacy.Bowlers;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Sync;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class BowlerWeeklySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<BowlerWeeklySyncJob> logger,
    TinProfiles tinProfiles,
    TinDifferenceAlerts differenceAlerts,
    TimeProvider clock)
{
    // One save per chunk, not one per run: Audit.EntityFramework writes every changed entry into one
    // audit property, and Azure Table Storage caps a property at 64 KB (see SyncSquadScores.cs).
    private const int SaveBatchSize = 50;

    // SQL Server takes at most 2,100 parameters in one command.
    private const int OwnedReadSize = 500;

    public async Task SyncAsync(DateTime since, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        var rows = await ReadRowsAsync(since, ct);

        var created = 0;
        var updated = 0;
        var unchanged = 0;
        var failedLegacyIds = new List<int>();
        var contactIssues = new List<(int LegacyBowlerId, LegacyContactProblem Problem)>();

        try
        {
            foreach (var chunk in rows.Chunk(SaveBatchSize))
            {
                foreach (var applied in await SaveChunkAsync(chunk, ct))
                {
                    if (applied.Outcome == Outcome.Failed)
                    {
                        // At most the deceased mark saved for this row, so it has no contact problems to report.
                        failedLegacyIds.Add(applied.Row.Id);
                        continue;
                    }

                    switch (applied.Outcome)
                    {
                        case Outcome.Created:
                            created++;
                            break;
                        case Outcome.Updated:
                            updated++;
                            break;
                        default:
                            unchanged++;
                            break;
                    }

                    contactIssues.AddRange(applied.Problems.Select(problem => (applied.Row.Id, problem)));
                }
            }
        }
        finally
        {
            // Cleared even when this run changed nothing or stops part way: an earlier run may have saved
            // rows and stopped before clearing, and its retry finds them already current.
            await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: CancellationToken.None);
        }

        logger.LogBowlerWeeklySyncCompleted(rows.Count, created, updated, unchanged, failedLegacyIds.Count);

        if (failedLegacyIds.Count > 0 || contactIssues.Count > 0)
        {
            await manualInterventionNotifier.NotifyAsync(BuildAlert(failedLegacyIds, contactIssues), ct);
        }

        await differenceAlerts.SendOwedAsync(ct);
    }

    // Deceased rows are read every run, because the Software's Deceased() changes no timestamp. One the window
    // does not cover is read for its mark alone, so its older values never replace the website's. A bowler whose name
    // the website owns is read too, to compare only.
    private async Task<List<PendingRow>> ReadRowsAsync(DateTime since, CancellationToken ct)
    {
        // The two filters never overlap. The second scans the table; a few thousand rows once a week is fine.
        const string changedSql = $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Audit_UpdatedTimestamp >= @Since
            """;
        const string unchangedDeceasedSql = $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Deceased = 1
                AND (Audit_UpdatedTimestamp IS NULL OR Audit_UpdatedTimestamp < @Since)
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var changed = await legacyConnection.QueryAsync<LegacyBowlerRow>(changedSql, new { Since = since });
        var deceased = await legacyConnection.QueryAsync<LegacyBowlerRow>(unchangedDeceasedSql, new { Since = since });
#pragma warning restore DAP005

        var read = changed.Concat(deceased).Select(row => row.Id).ToHashSet();
        var ownedIds = (await db.ListNameHeldLegacyIdsAsync(ct)).Where(id => !read.Contains(id)).ToList();
        List<LegacyBowlerRow> owned = [];
        const string ownedSql = $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id IN @Ids
            """;

        foreach (var ids in ownedIds.Chunk(OwnedReadSize))
        {
#pragma warning disable DAP005
            owned.AddRange(await legacyConnection.QueryAsync<LegacyBowlerRow>(
                new CommandDefinition(ownedSql, new { Ids = ids }, cancellationToken: ct)));
#pragma warning restore DAP005
        }

        return [.. changed.Select(row => new PendingRow(row, MarkOnly: false))
            .Concat(deceased.Select(row => new PendingRow(row, MarkOnly: true)))
            .Concat(owned.Select(row => new PendingRow(row, MarkOnly: false, CompareOnly: true)))
            .OrderBy(pending => pending.Row.Id)];
    }

    // One end-of-run alert: failed rows (existing title and fields) plus contact problems grouped by reason.
    private static DiscordAlert BuildAlert(
        List<int> failedLegacyIds, List<(int LegacyBowlerId, LegacyContactProblem Problem)> contactIssues)
    {
        var fields = new Dictionary<string, string>();
        var body = new List<string>();

        if (failedLegacyIds.Count > 0)
        {
            fields["FailedBowlerCount"] = failedLegacyIds.Count.ToString(CultureInfo.InvariantCulture);
            fields["LegacyBowlerIds"] = DiscordFieldFormatter.JoinLines(
                [.. failedLegacyIds.Select(id => id.ToString(CultureInfo.InvariantCulture))]);
            body.Add("These legacy bowlers could not be synced to the website (see the job log for each reason). Fix the data in the Software; next week's run picks them up.");
        }

        if (contactIssues.Count > 0)
        {
            LegacyContactAlerts.AddFields(fields, contactIssues);
            body.Add(LegacyContactAlerts.Body);
        }

        return new DiscordAlert(
            DiscordAlertSeverity.Warning,
            failedLegacyIds.Count > 0 ? "Bowlers failed in weekly sync" : LegacyContactAlerts.Title,
            string.Join(" ", body),
            fields);
    }

    // Saves the chunk in one call. If the database rejects it (a unique-key race with NewBowlerSyncJob,
    // a concurrency conflict), retry row by row so one bad bowler goes to the alert and the rest still
    // save, instead of the whole run failing and retrying.
    private async Task<List<Applied>> SaveChunkAsync(PendingRow[] chunk, CancellationToken ct)
    {
        try
        {
            var outcomes = await ApplyAsync(chunk, ct);
            await db.SaveChangesAsync(ct);
            return outcomes;
        }
        catch (DbUpdateException exception)
        {
            logger.LogBowlerWeeklySyncChunkFailed(exception, chunk.Length);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        List<Applied> results = [with(chunk.Length)];

        foreach (var pending in chunk)
        {
            results.Add(await SaveRowAsync(pending, ct));
        }

        return results;
    }

    // A row changed on the website while it was being applied is reloaded and applied once more: the clash says
    // nothing about the Software's data, so it must not reach the "fix it in the Software" alert.
    private async Task<Applied> SaveRowAsync(PendingRow pending, CancellationToken ct)
    {
        var row = pending.Row;
        var retried = false;

        while (true)
        {
            try
            {
                var outcome = (await ApplyAsync([pending], ct)).Single();
                await db.SaveChangesAsync(ct);
                return outcome;
            }
            catch (DbUpdateConcurrencyException exception) when (!retried)
            {
                retried = true;
                logger.LogBowlerWeeklySyncRowConflict(exception, row.Id);
            }
            catch (DbUpdateException exception)
            {
                logger.LogBowlerWeeklySyncRowSaveFailed(exception, row.Id);
                await TrySaveDeceasedMarkAsync(row, ct);
                return new Applied(row, Outcome.Failed, []);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    // The row is already counted as failed; a rejected mark must not stop the rows after it.
    private async Task TrySaveDeceasedMarkAsync(LegacyBowlerRow row, CancellationToken ct)
    {
        try
        {
            await db.SaveLegacyDeceasedMarkAloneAsync(row, ct);
        }
        catch (DbUpdateException exception)
        {
            logger.LogBowlerWeeklySyncRowSaveFailed(exception, row.Id);
        }
    }

    private async Task<List<Applied>> ApplyAsync(PendingRow[] chunk, CancellationToken ct)
    {
        var legacyIds = chunk.Select(pending => (int?)pending.Row.Id).ToList();
        var existingByLegacyId = await db.Set<Bowler>()
            .Where(bowler => legacyIds.Contains(bowler.LegacyId))
            .ToDictionaryAsync(bowler => bowler.LegacyId!.Value, ct);

        var profiles = await db.FindTaxProfilesAsync([.. existingByLegacyId.Values.Select(bowler => bowler.Id)], ct);
        var now = clock.GetUtcNow();
        List<Applied> applied = [with(chunk.Length)];

        foreach (var pending in chunk)
        {
            var existing = existingByLegacyId.GetValueOrDefault(pending.Row.Id);
            var profile = existing is null ? null : profiles.GetValueOrDefault(existing.Id);
            var result = Apply(await RefreshAsync(pending, existing, ct), existing, profile, now);

            if (result.Outcome != Outcome.Failed && profile is not null
                && await tinProfiles.ResetIfChangedAsync(profile, existing!.Name, ct))
            {
                result = Updated(existing, pending.Row, result.Problems);
            }

            applied.Add(result);
        }

        return applied;
    }

    // The rows are all read before any is applied, so an address sent in between makes its row look like the replaced
    // address came back. Read that row again: only the Software's present value says whether it did.
    private async Task<PendingRow> RefreshAsync(PendingRow pending, Bowler? existing, CancellationToken ct)
    {
        if (pending.MarkOnly || pending.CompareOnly || existing is null || !LegacyBowlerMapping.ShowsReplacedAddress(existing, pending.Row))
        {
            return pending;
        }

        const string sql = $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """;

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var current = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerRow>(
            new CommandDefinition(sql, new { pending.Row.Id }, cancellationToken: ct));
#pragma warning restore DAP005

        return current is null ? pending : pending with { Row = current };
    }

    private Applied Apply(PendingRow pending, Bowler? existing, BowlerTaxProfile? profile, DateTimeOffset now)
    {
        var row = pending.Row;

        if (existing is null)
        {
            var created = LegacyBowlerMapping.CreateBowler(row, logger);

            if (created.IsError)
            {
                logger.LogLegacyBowlerWeeklySyncFailed(row.Id, string.Join("; ", created.Errors.Select(error => error.Description)));
                return new Applied(row, Outcome.Failed, []);
            }

            db.Set<Bowler>().Add(created.Value.Bowler);
            return new Applied(row, Outcome.Created, created.Value.ContactProblems);
        }

        if (pending.MarkOnly || pending.CompareOnly)
        {
            var marked = pending.MarkOnly && existing.ApplyLegacyDeceasedMark(row);
            var compared = profile?.CompareNameWithSoftware(existing.Name, row, now) == true;

            return marked || compared
                ? Updated(existing, row, [])
                : new Applied(row, Outcome.Unchanged, []);
        }

        var applied = existing.ApplyLegacyUpdate(row, profile, now, logger);

        if (applied.IsError)
        {
            logger.LogLegacyBowlerWeeklySyncFailed(row.Id, string.Join("; ", applied.Errors.Select(error => error.Description)));
            existing.ApplyLegacyDeceasedMark(row);
            return new Applied(row, Outcome.Failed, []);
        }

        // Most of the window already matches: skip the no-op write and audit.
        return applied.Value.Changed
            ? Updated(existing, row, applied.Value.Problems)
            : new Applied(row, Outcome.Unchanged, applied.Value.Problems);
    }

    // Same owned-Name audit workaround as UpdateBowlerSyncJob: force Bowler's own entry to
    // Modified so the audit event carries the bowler's ids, not just an owned entry.
    private Applied Updated(Bowler bowler, LegacyBowlerRow row, IReadOnlyList<LegacyContactProblem> problems)
    {
        db.Entry(bowler).State = EntityState.Modified;
        return new Applied(row, Outcome.Updated, problems);
    }

    // MarkOnly: read only because it is deceased. A bowler the website lacks is still created in full.
    // CompareOnly: read only because the website owns the name, so nothing is copied.
    private sealed record PendingRow(LegacyBowlerRow Row, bool MarkOnly, bool CompareOnly = false);

    private sealed record Applied(LegacyBowlerRow Row, Outcome Outcome, IReadOnlyList<LegacyContactProblem> Problems);

    private enum Outcome
    {
        Created,
        Updated,
        Unchanged,
        Failed
    }
}

internal static partial class BowlerWeeklySyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Weekly bowler sync finished: {Total} read from the Software, {Created} created, {Updated} updated, {Unchanged} already current, {Failed} failed.")]
    public static partial void LogBowlerWeeklySyncCompleted(this ILogger<BowlerWeeklySyncJob> logger, int total, int created, int updated, int unchanged, int failed);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Weekly sync could not apply legacy bowler {LegacyBowlerId}: {Errors}.")]
    public static partial void LogLegacyBowlerWeeklySyncFailed(this ILogger<BowlerWeeklySyncJob> logger, int legacyBowlerId, string errors);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Weekly sync could not save a chunk of {Count} bowlers; retrying each bowler on its own.")]
    public static partial void LogBowlerWeeklySyncChunkFailed(this ILogger<BowlerWeeklySyncJob> logger, Exception exception, int count);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Weekly sync could not save legacy bowler {LegacyBowlerId}.")]
    public static partial void LogBowlerWeeklySyncRowSaveFailed(this ILogger<BowlerWeeklySyncJob> logger, Exception exception, int legacyBowlerId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} changed on the website during the weekly sync; reloading and applying it again.")]
    public static partial void LogBowlerWeeklySyncRowConflict(this ILogger<BowlerWeeklySyncJob> logger, Exception exception, int legacyBowlerId);
}