using System.Data;
using System.Globalization;

using Dapper;

using Hangfire;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Registrations;

namespace Neba.Api.Legacy.Sync;

internal sealed class RegistrationWeeklySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<RegistrationWeeklySyncJob> logger)
{
    // After the bowler, membership and SSN steps.
    public static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(45);

    // More than this and the port script has not run, or something is badly wrong: a person decides.
    internal const int MaxMissingPerRun = 500;

    internal const int MaxDeletesPerRun = 10;

    public async Task SyncAsync(DateTime since, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        // Both sides are read in full: finding missing and extra rows needs every ID, whatever its age.
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var software = (await legacyConnection.QueryAsync<CheckInKey>(
            """
            SELECT
                Id,
                BowlerId,
                SquadId,
                Paid,
                CAST(CASE WHEN Audit_UpdatedTimestamp >= @Since THEN 1 ELSE 0 END AS bit) AS Changed
            FROM
                CheckIns
            """,
            new { Since = since })).ToList();
#pragma warning restore DAP005

        // Registrations made on the website (null LegacyId) are never in this list.
        var website = await db.Registrations.AsNoTracking()
            .Where(r => r.LegacyId != null)
            .Select(r => new WebsiteRow { LegacyId = r.LegacyId!.Value, Status = r.Status, LegacySquadId = r.Squad.LegacyId, LegacyBowlerId = r.Bowler.LegacyId })
            .ToListAsync(ct);

        if (software.Count == 0 && website.Count > 0)
        {
            await AlertAsync("the Software returned no check-ins; check the connection and database", [], ct);
            return;
        }

        var websiteBowlers = website.ToDictionary(row => row.LegacyId, row => row.LegacyBowlerId);
        var softwareIds = software.Select(row => row.Id).ToHashSet();

        // The Software's bowler merge moves check-ins without touching the timestamp, so compare the bowler too.
        var changed = software
            .Where(row => websiteBowlers.TryGetValue(row.Id, out var bowlerId) && (row.Changed || bowlerId != row.BowlerId))
            .Select(row => row.Id)
            .ToList();
        var notOnWebsite = FindNotOnWebsite(software, website);

        // These cannot load until the squad is on the website, so they are not queued and do not count toward the limit.
        // Only recent ones alert: past ones would repeat every Monday.
        var websiteSquadIds = (await db.Set<Squad>()
            .Where(squad => squad.LegacyId != null)
            .Select(squad => squad.LegacyId!.Value)
            .ToListAsync(ct)).ToHashSet();
        var noSquad = notOnWebsite.Where(row => !websiteSquadIds.Contains(row.SquadId)).ToList();
        var noSquadChanged = noSquad.Where(row => row.Changed).Select(row => row.Id).ToList();
        var missing = notOnWebsite.Where(row => websiteSquadIds.Contains(row.SquadId)).Select(row => row.Id).ToList();
        var extra = await FindExtraAsync(website.Where(row => !softwareIds.Contains(row.LegacyId)));

        logger.LogRegistrationWeeklySync(software.Count, website.Count, changed.Count, missing.Count, noSquad.Count, extra.Count);

        var tooManyMissing = missing.Count > MaxMissingPerRun;
        var tooManyExtra = extra.Count > MaxDeletesPerRun;

        foreach (var id in changed.Concat(tooManyMissing ? [] : missing))
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(id, CancellationToken.None));
        }

        foreach (var id in tooManyExtra ? [] : extra)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.DeleteAsync(id, CancellationToken.None));
        }

        // Alerts go last: a failed post throws, and must not stop the jobs above from being queued.
        if (noSquadChanged.Count > 0)
        {
            await AlertAsync("their squads are not on the website", noSquadChanged, ct);
        }

        if (tooManyMissing)
        {
            await AlertAsync($"more than {MaxMissingPerRun} check-ins are missing from the website; run the registration port script if it has not run", missing, ct);
        }

        if (tooManyExtra)
        {
            await AlertAsync($"more than {MaxDeletesPerRun} registrations are no longer in the Software; none were deleted", extra, ct);
        }
    }

    private static List<CheckInKey> FindNotOnWebsite(List<CheckInKey> software, List<WebsiteRow> website)
    {
        var websiteIds = website.Select(row => row.LegacyId).ToHashSet();

        // A known duplicate is not missing: the website holds the bowler's other check-in in that squad.
        var held = software
            .Where(row => websiteIds.Contains(row.Id))
            .Select(row => (row.BowlerId, row.SquadId))
            .ToHashSet();

        // A paid check-in takes the place of an unpaid one (RegistrationSyncJob.ClearSpotAsync), so a paid
        // duplicate of an unpaid registration is still queued.
        var unpaidIds = website
            .Where(row => row.Status == RegistrationStatus.Reserved)
            .Select(row => row.LegacyId)
            .ToHashSet();
        var heldUnpaid = software
            .Where(row => unpaidIds.Contains(row.Id))
            .Select(row => (row.BowlerId, row.SquadId))
            .ToHashSet();

        return [.. software
            .Where(row => !websiteIds.Contains(row.Id)
                && (!held.Contains((row.BowlerId, row.SquadId))
                    || (row.Paid && heldUnpaid.Contains((row.BowlerId, row.SquadId)))))];
    }

    private async Task<List<int>> FindExtraAsync(IEnumerable<WebsiteRow> notInSoftware)
    {
        var completedSquadIds = await LegacyCompletedSquads.ReadAsync(legacyConnection);

        return [.. notInSoftware
            .Where(row => row.Status != RegistrationStatus.Reserved
                || row.LegacySquadId is not { } squadId
                || !completedSquadIds.Contains(squadId))
            .Select(row => row.LegacyId)];
    }

    private Task AlertAsync(string reason, List<int> ids, CancellationToken ct)
    {
        logger.LogRegistrationWeeklySyncGuardTripped(reason, ids.Count);

        return manualInterventionNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Registrations skipped in weekly sync",
                $"Some registrations were left alone: {reason}.",
                new Dictionary<string, string>
                {
                    ["Count"] = ids.Count.ToString(CultureInfo.InvariantCulture),
                    ["LegacyCheckInIds"] = DiscordFieldFormatter.JoinIds(ids)
                }),
            ct);
    }

    private sealed record CheckInKey(int Id, int BowlerId, int SquadId, bool Paid, bool Changed);

    private sealed record WebsiteRow
    {
        public required int LegacyId { get; init; }
        public required RegistrationStatus Status { get; init; }
        public required int? LegacySquadId { get; init; }
        public required int? LegacyBowlerId { get; init; }
    }
}

internal static partial class RegistrationWeeklySyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Weekly registration sync: {SoftwareCount} check-ins in the Software, {WebsiteCount} on the website; {Changed} changed, {Missing} missing, {NoSquad} with no squad here, {Extra} extra.")]
    public static partial void LogRegistrationWeeklySync(this ILogger<RegistrationWeeklySyncJob> logger, int softwareCount, int websiteCount, int changed, int missing, int noSquad, int extra);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Weekly registration sync left {Count} registrations alone: {Reason}.")]
    public static partial void LogRegistrationWeeklySyncGuardTripped(this ILogger<RegistrationWeeklySyncJob> logger, string reason, int count);
}