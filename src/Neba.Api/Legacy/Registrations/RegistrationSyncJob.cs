using System.Data;
using System.Globalization;

using Dapper;

using Hangfire;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Bowlers;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Registrations;

internal sealed class RegistrationSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IKeyedLockProvider locks,
    IBackgroundJobClient jobs,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<RegistrationSyncJob> logger)
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    // A check-in that cannot be saved fails on every call; staff need to hear about each problem once a day.
    private static readonly TimeSpan RepeatAlertInterval = TimeSpan.FromDays(1);

    public async Task UpsertAsync(int legacyCheckInId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();
        using var held = await LockAsync(legacyCheckInId, ct);

        var row = await ReadAsync(legacyCheckInId);

        if (row is null)
        {
            // Only a delete call deletes. The Software clears unpaid check-ins when a tournament completes,
            // and the website keeps those.
            logger.LogLegacyCheckInNotFound(legacyCheckInId);
            return;
        }

        await ApplyAsync(row, ct);
    }

    public async Task DeleteAsync(int legacyCheckInId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();
        using var held = await LockAsync(legacyCheckInId, ct);

        var row = await ReadAsync(legacyCheckInId);

        if (row is not null)
        {
            // Still in the Software, so match it instead of deleting.
            logger.LogLegacyCheckInStillExists(legacyCheckInId);
            await ApplyAsync(row, ct);
            return;
        }

        var place = await FindPlaceAsync(legacyCheckInId, ct);

        if (place is null)
        {
            logger.LogRegistrationAlreadyDeleted(legacyCheckInId);
            return;
        }

        await RemoveAsync(place.Registration, ct);
        await QueueOtherCheckInAsync(place);
    }

    private Task<Place?> FindPlaceAsync(int legacyCheckInId, CancellationToken ct)
        => db.Registrations
            .Where(r => r.LegacyId == legacyCheckInId)
            .Select(r => new Place(r, r.Squad.LegacyId, r.Bowler.LegacyId))
            .SingleOrDefaultAsync(ct);

    // The bowler may have a second check-in in the squad, refused as a duplicate while this one held the place.
    private async Task QueueOtherCheckInAsync(Place left)
    {
        if (left.LegacySquadId is not { } legacySquadId || left.LegacyBowlerId is not { } legacyBowlerId)
        {
            return;
        }

#pragma warning disable DAP005
        var checkInIds = await legacyConnection.QueryAsync<int>(
            "SELECT Id FROM CheckIns WHERE SquadId = @SquadId AND BowlerId = @BowlerId ORDER BY Id",
            new { SquadId = legacySquadId, BowlerId = legacyBowlerId });
#pragma warning restore DAP005

        foreach (var checkInId in checkInIds)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(checkInId, CancellationToken.None));
        }
    }

    private async Task ApplyAsync(LegacyCheckInRow row, CancellationToken ct)
    {
        var squad = await db.Set<Squad>()
            .Where(s => s.LegacyId == row.SquadId)
            .Select(s => new { s.Id })
            .SingleOrDefaultAsync(ct);

        if (squad is null)
        {
            logger.LogLegacySquadNotSyncedForRegistration(row.SquadId, row.Id);

            // It has moved, so it no longer belongs in the squad the website has it in.
            if (await FindPlaceAsync(row.Id, ct) is { } stale)
            {
                await RemoveAsync(stale.Registration, ct);
                await QueueOtherCheckInAsync(stale);
            }

            await AlertUnknownSquadAsync(row, ct);
            return;
        }

        var bowler = await db.Set<Bowler>()
            .Where(b => b.LegacyId == row.BowlerId)
            .Select(b => new { b.Id })
            .SingleOrDefaultAsync(ct);

        // A new bowler's own call may still be running. If both create the bowler, the unique LegacyId index
        // fails one of them and Hangfire's retry finds the bowler.
        var created = bowler is null ? await CreateBowlerAsync(row, ct) : null;
        var bowlerCreated = created is not null;

        if ((bowler?.Id ?? created?.Id) is not { } bowlerId)
        {
            return;
        }

        var place = await FindPlaceAsync(row.Id, ct);
        var existing = place?.Registration;

        if (existing is not null && (existing.BowlerId != bowlerId || existing.SquadId != squad.Id))
        {
            // The Software's bowler merge moves a check-in to another bowler. Saved with the bowler above, if new.
            db.Registrations.Remove(existing);
            await db.SaveChangesAsync(ct);
            existing = null;

            if (bowlerCreated)
            {
                // Saved just now, so a retry would find the bowler and skip this.
                await AfterBowlerCreatedAsync(row.BowlerId, ct);
                bowlerCreated = false;
            }

            await QueueOtherCheckInAsync(place!);
        }

        if (existing is null && !await ClearSpotAsync(row, squad.Id, bowlerId, ct))
        {
            return;
        }

        if (!await StageRegistrationAsync(row, existing, squad.Id, bowlerId, ct))
        {
            return;
        }

        // Writes nothing when the registration already matches.
        await db.SaveChangesAsync(ct);

        if (bowlerCreated)
        {
            await AfterBowlerCreatedAsync(row.BowlerId, ct);
        }
    }

    // Adds or updates the registration without saving. Returns false when the check-in cannot make one.
    private async Task<bool> StageRegistrationAsync(
        LegacyCheckInRow row,
        Registration? existing,
        SquadId squadId,
        BowlerId bowlerId,
        CancellationToken ct)
    {
        var status = LegacyRegistrationMapping.MapStatus(row.Paid);
        var lane = LegacyRegistrationMapping.MapLane(row.Assignment);

        // No assignment yet is normal; only text that cannot be read is worth a warning.
        if (lane is null && !string.IsNullOrWhiteSpace(row.Assignment))
        {
            logger.LogLegacyLaneUnreadable(row.Id);
        }

        var membershipId = await FindMembershipAsync(row, ct);

        if (existing is not null)
        {
            existing.UpdateFromLegacy(status, lane, membershipId);
            return true;
        }

        var registration = Registration.CreateFromLegacy(row.Id, squadId, bowlerId, status, lane, membershipId);

        if (registration.IsError)
        {
            logger.LogRegistrationApplyFailed(row.Id, registration.FirstError.Code);
            return false;
        }

        db.Registrations.Add(registration.Value);

        return true;
    }

    private async Task AfterBowlerCreatedAsync(int legacyBowlerId, CancellationToken ct)
    {
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
        jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));
    }

    // A bowler has one registration per squad. Returns false when another one holds the place and must stay.
    // A paid check-in takes the place of an unpaid one: paid registrations are what 1099 Pay counts.
    private async Task<bool> ClearSpotAsync(LegacyCheckInRow row, SquadId squadId, BowlerId bowlerId, CancellationToken ct)
    {
        var other = await db.Registrations
            .SingleOrDefaultAsync(r => r.SquadId == squadId && r.BowlerId == bowlerId, ct);

        if (other is null)
        {
            return true;
        }

        if (other.LegacyId is { } otherLegacyId)
        {
            var otherRow = await ReadAsync(otherLegacyId);

            if (otherRow is null)
            {
                // Deleted and added again; the first check-in's delete call is still on its way.
                await RemoveAsync(other, ct);
                return true;
            }

            if (otherRow.SquadId != row.SquadId || otherRow.BowlerId != row.BowlerId)
            {
                // Moved, and its own update has not run yet. Queued again in case that call was lost.
                await RemoveAsync(other, ct);
                jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(otherLegacyId, CancellationToken.None));
                return true;
            }

            if (row.Paid && !otherRow.Paid)
            {
                // Alert before removing: a retry after the removal would find no duplicate.
                await ReportDuplicateAsync(row, keptLegacyCheckInId: row.Id, leftOutLegacyCheckInId: otherLegacyId, ct);
                await RemoveAsync(other, ct);
                return true;
            }
        }

        await ReportDuplicateAsync(row, keptLegacyCheckInId: other.LegacyId, leftOutLegacyCheckInId: row.Id, ct);

        return false;
    }

    private Task ReportDuplicateAsync(
        LegacyCheckInRow row,
        int? keptLegacyCheckInId,
        int leftOutLegacyCheckInId,
        CancellationToken ct)
    {
        logger.LogDuplicateRegistration(leftOutLegacyCheckInId, keptLegacyCheckInId);

        return AlertOnceADayAsync(
            $"registration-duplicate:{Text(leftOutLegacyCheckInId)}",
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Bowler registered twice in one squad",
                "The website holds one registration for a bowler in a squad: a paid check-in over an unpaid one, otherwise the one it already had. If the Software has two check-ins, delete the wrong one there. This alert is sent once a day for each check-in left out.",
                new Dictionary<string, string>
                {
                    ["LeftOutLegacyCheckInId"] = Text(leftOutLegacyCheckInId),
                    ["KeptLegacyCheckInId"] = keptLegacyCheckInId is { } kept ? Text(kept) : "None (made on the website)",
                    ["LegacySquadId"] = Text(row.SquadId),
                    ["LegacyBowlerId"] = Text(row.BowlerId)
                }),
            ct);
    }

    // Also deletes the membership bought with it, but only when the Software no longer has that membership.
    private async Task RemoveAsync(Registration registration, CancellationToken ct)
    {
        if (registration.BowlerMembershipId is { } membershipId)
        {
            var membership = await db.Set<BowlerMembership>().SingleOrDefaultAsync(m => m.Id == membershipId, ct);

            if (membership?.LegacyId is { } legacyMembershipId && !await MembershipExistsAsync(legacyMembershipId))
            {
                db.Set<BowlerMembership>().Remove(membership);
            }
        }

        // Not ExecuteDeleteAsync: it skips Audit.EntityFramework, so no audit event would record the delete.
        db.Registrations.Remove(registration);
        await db.SaveChangesAsync(ct);
    }

    private async Task<BowlerMembershipId?> FindMembershipAsync(LegacyCheckInRow row, CancellationToken ct)
    {
        if (row.MembershipId is not { } legacyMembershipId)
        {
            return null;
        }

        var membership = await db.Set<BowlerMembership>()
            .Where(m => m.LegacyId == legacyMembershipId)
            .Select(m => new { m.Id })
            .SingleOrDefaultAsync(ct);

        if (membership is null)
        {
            // Normal for a membership bought just now: BowlerMembershipSyncJob adds the link when it saves it.
            logger.LogMembershipNotSyncedForRegistration(legacyMembershipId, row.Id);
        }

        return membership?.Id;
    }

    private async Task<Bowler?> CreateBowlerAsync(LegacyCheckInRow checkIn, CancellationToken ct)
    {
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerRow>(
            $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """,
            new { Id = checkIn.BowlerId });
#pragma warning restore DAP005

        if (row is null)
        {
            logger.LogLegacyBowlerMissingForRegistration(checkIn.BowlerId, checkIn.Id);
            await AlertBowlerNotCreatedAsync(checkIn, ct);
            return null;
        }

        var created = LegacyBowlerMapping.CreateBowler(row, logger);

        if (created.IsError)
        {
            logger.LogRegistrationApplyFailed(checkIn.Id, created.FirstError.Code);
            await AlertBowlerNotCreatedAsync(checkIn, ct);
            return null;
        }

        // Alert before saving, as NewBowlerSyncJob does: a retry after the save would skip this.
        if (created.Value.ContactProblems.Count > 0)
        {
            await manualInterventionNotifier.NotifyAsync(
                LegacyContactAlerts.Create(checkIn.BowlerId, created.Value.ContactProblems), ct);
        }

        db.Set<Bowler>().Add(created.Value.Bowler);

        return created.Value.Bowler;
    }

    private Task AlertBowlerNotCreatedAsync(LegacyCheckInRow row, CancellationToken ct)
        => AlertOnceADayAsync(
            $"registration-bowler-not-created:{Text(row.BowlerId)}",
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Registration skipped: bowler could not be created",
                "This check-in's bowler is not on the website and could not be created from the Software. Fix the bowler there, then send the squad's registrations again. This alert is sent once a day for each bowler.",
                new Dictionary<string, string>
                {
                    ["LegacyCheckInId"] = Text(row.Id),
                    ["LegacyBowlerId"] = Text(row.BowlerId)
                }),
            ct);

    private Task AlertUnknownSquadAsync(LegacyCheckInRow row, CancellationToken ct)
        => AlertOnceADayAsync(
            $"registration-unknown-squad:{Text(row.SquadId)}",
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Registrations skipped: squad not on the website",
                "Check-ins arrived for a squad the website does not have. Send the New Tournament job again, then the squad's registrations. This alert is sent once a day for each squad.",
                new Dictionary<string, string>
                {
                    ["LegacySquadId"] = Text(row.SquadId),
                    ["LegacyCheckInId"] = Text(row.Id)
                }),
            ct);

    // The alert is sent inside the factory: if sending fails nothing is stored, and the next check-in tries again.
    private async Task AlertOnceADayAsync(string key, DiscordAlert alert, CancellationToken ct)
        => await cache.GetOrSetAsync<bool>(
            key,
            async (_, token) =>
            {
                await manualInterventionNotifier.NotifyAsync(alert, token);
                return true;
            },
            new FusionCacheEntryOptions(RepeatAlertInterval),
            token: ct);

    // Two calls for one check-in never overlap. A timeout throws so Hangfire tries again.
    private async Task<IDisposable> LockAsync(int legacyCheckInId, CancellationToken ct)
        => await locks.TryAcquireAsync($"registration-sync:{Text(legacyCheckInId)}", LockWait, ct)
            ?? throw new InvalidOperationException($"Another sync holds legacy check-in {Text(legacyCheckInId)}.");

    private Task<LegacyCheckInRow?> ReadAsync(int legacyCheckInId)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        return legacyConnection.QuerySingleOrDefaultAsync<LegacyCheckInRow>(
            """
            SELECT
                Id,
                BowlerId,
                SquadId,
                Paid,
                Assignment,
                MembershipDue_Id AS MembershipId
            FROM
                CheckIns
            WHERE
                Id = @Id
            """,
            new { Id = legacyCheckInId });
#pragma warning restore DAP005
    }

    private async Task<bool> MembershipExistsAsync(int legacyMembershipId)
    {
#pragma warning disable DAP005
        return await legacyConnection.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM BowlerMemberships WHERE Id = @Id",
            new { Id = legacyMembershipId }) > 0;
#pragma warning restore DAP005
    }

    // A registration and the Software's IDs for the squad and bowler it sits under.
    private sealed record Place(Registration Registration, int? LegacySquadId, int? LegacyBowlerId);

    private static string Text(int value)
        => value.ToString(CultureInfo.InvariantCulture);
}

internal static partial class RegistrationSyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Legacy check-in {LegacyCheckInId} is not in the Software; nothing to update.")]
    public static partial void LogLegacyCheckInNotFound(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Delete called for legacy check-in {LegacyCheckInId}, but the Software still has it; updating the registration instead.")]
    public static partial void LogLegacyCheckInStillExists(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "No registration for legacy check-in {LegacyCheckInId}; nothing to delete.")]
    public static partial void LogRegistrationAlreadyDeleted(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy squad {LegacySquadId} (for check-in {LegacyCheckInId}) is not on the website; skipping sync.")]
    public static partial void LogLegacySquadNotSyncedForRegistration(this ILogger<RegistrationSyncJob> logger, int legacySquadId, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} (for check-in {LegacyCheckInId}) is not in the Software; skipping sync.")]
    public static partial void LogLegacyBowlerMissingForRegistration(this ILogger<RegistrationSyncJob> logger, int legacyBowlerId, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Legacy membership {LegacyBowlerMembershipId} (for check-in {LegacyCheckInId}) is not on the website yet; saving the registration without it.")]
    public static partial void LogMembershipNotSyncedForRegistration(this ILogger<RegistrationSyncJob> logger, int legacyBowlerMembershipId, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The lane on legacy check-in {LegacyCheckInId} could not be read; saving the registration without one.")]
    public static partial void LogLegacyLaneUnreadable(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy check-in {LegacyCheckInId} repeats a bowler in a squad; kept the registration for check-in {KeptLegacyCheckInId}.")]
    public static partial void LogDuplicateRegistration(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId, int? keptLegacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Could not apply legacy check-in {LegacyCheckInId}: {ErrorCode}.")]
    public static partial void LogRegistrationApplyFailed(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId, string errorCode);
}