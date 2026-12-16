using System.Diagnostics.CodeAnalysis;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class RefreshPendingTinChecksJobHandler(
    AppDbContext db,
    TinProfiles profiles,
    ITinMatcher matcher,
    TinDifferenceAlerts differenceAlerts,
    IKeyedLockProvider locks,
    IManualInterventionNotifier notifier,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock,
    ILogger<RefreshPendingTinChecksJobHandler> logger)
    : IBackgroundJobHandler<RefreshPendingTinChecksJob>
{
    // A send may still be running.
    private static readonly TimeSpan SendGrace = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan LostAfter = TimeSpan.FromHours(24);

    private const int FingerprintChunkSize = 500;

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "One bowler's failure is logged and must not stop the rest; the next run tries again.")]
    public async Task ExecuteAsync(RefreshPendingTinChecksJob job, CancellationToken cancellationToken)
    {
        // Not [DisableConcurrentExecution]: Hangfire reads job filters from the shared scheduler method.
        using var held = await locks.TryAcquireAsync(
            RefreshPendingTinChecksJob.RecurringJobId, TimeSpan.Zero, cancellationToken);

        if (held is null)
        {
            return;
        }

        await ResetChangedPairsAsync(cancellationToken);

        var pending = await db.BowlerTaxProfiles.AsNoTracking()
            .Where(profile => profile.Status == TinStatus.Pending)
            .Select(profile => profile.BowlerId)
            .ToListAsync(cancellationToken);

        foreach (var bowlerId in pending)
        {
            try
            {
                await RefreshAsync(bowlerId, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogTinRefreshFailed(exception, bowlerId);
            }
        }

        db.ChangeTracker.Clear();

        // A send saved during this run turns the recurring look back on with its follow-ups.
        if (await db.BowlerTaxProfiles.AnyAsync(profile => profile.Status == TinStatus.Pending, cancellationToken))
        {
            scheduler.WatchPendingChecks();
        }
        else
        {
            scheduler.StopWatchingPendingChecks();
        }

        await differenceAlerts.SendOwedAsync(cancellationToken);
    }

    // The SSN is saved on its own, so a change to it can reach here without a reset.
    private async Task ResetChangedPairsAsync(CancellationToken ct)
    {
        var stored = await db.BowlerTaxProfiles.AsNoTracking()
            .Where(profile => profile.PairHash != null)
            .Select(profile => new { profile.BowlerId, profile.PairHash })
            .ToListAsync(ct);

        // Chunked, so every checked bowler never rides in one query or one dictionary.
        foreach (var chunk in stored.Chunk(FingerprintChunkSize))
        {
            var seen = await profiles.ReadFingerprintsAsync([.. chunk.Select(row => row.BowlerId)], ct);

            foreach (var row in chunk)
            {
                if (!seen.TryGetValue(row.BowlerId, out var first)
                    || string.Equals(first.PairHash, row.PairHash, StringComparison.Ordinal))
                {
                    continue;
                }

                await ResetOneAsync(row.BowlerId, ct);
            }
        }
    }

    private async Task ResetOneAsync(BowlerId bowlerId, CancellationToken ct)
    {
        using var held = await profiles.LockAsync(bowlerId, ct);

        if (held is null)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var profile = await profiles.FindAsync(bowlerId, ct);

        // Read again under the lock: the name or SSN may have changed, and been checked, since the first read.
        var current = await profiles.ReadFingerprintAsync(bowlerId, ct);

        if (current is not null && profile?.ResetIfPairChanged(current) == true)
        {
            // A conflict is picked up by the next run.
            await profiles.SaveOrConflictAsync(ct);
        }
    }

    private async Task RefreshAsync(BowlerId bowlerId, CancellationToken ct)
    {
        using var held = await profiles.LockAsync(bowlerId, ct);

        if (held is null)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var profile = await profiles.FindAsync(bowlerId, ct);

        if (profile is not { RequestId: { } requestId, LastAttemptAtUtc: { } sentAt }
            || profile.Status != TinStatus.Pending)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var age = now - sentAt;

        if (profile.SubmissionId is null && age < SendGrace)
        {
            return;
        }

        var answer = profile.SubmissionId is null
            ? await FindLostAsync(profile, requestId, sentAt, age, ct)
            : await GetAnswerAsync(profile, ct);

        await profiles.TrackBowlerAsync(bowlerId, ct);
        var current = await profiles.ReadFingerprintAsync(bowlerId, ct);

        if (current is not null
            && profile.ApplyResult(requestId, current, answer, now)
            && profile.Status == TinStatus.Verified)
        {
            await profiles.TouchBowlerAsync(bowlerId, ct);
        }

        await FlagIfStuckAsync(profile, answer, age, ct);
        await profiles.SaveOrConflictAsync(ct);
    }

    // For a send whose reply never arrived.
    private async Task<TinAnswer> FindLostAsync(
        BowlerTaxProfile profile, Guid requestId, DateTimeOffset sentAt, TimeSpan age, CancellationToken ct)
    {
        var day = DateOnly.FromDateTime(sentAt.UtcDateTime);
        var found = await matcher.FindAsync(requestId, day.AddDays(-1), day.AddDays(1), ct);

        if (found.Outcome == TinLookupOutcome.Found)
        {
            profile.RecordSubmission(requestId, found.SubmissionId!, found.RecordId!);

            return found.Answer;
        }

        // Only a clear "not there" returns the try. An unreachable TaxBandits says nothing.
        if (found.Outcome == TinLookupOutcome.NotFound && age >= LostAfter)
        {
            profile.ReturnTry(requestId, TinCheckCodes.NotReceived);
        }

        return TinAnswer.Pending;
    }

    private async Task<TinAnswer> GetAnswerAsync(BowlerTaxProfile profile, CancellationToken ct)
    {
        var status = await matcher.GetStatusAsync(profile.SubmissionId!, profile.RecordId!, ct);

        return status.Outcome == TinLookupOutcome.Found ? status.Answer : TinAnswer.Pending;
    }

    // Alerts before the caller saves, so a failed post is sent again.
    private Task FlagIfStuckAsync(BowlerTaxProfile profile, TinAnswer answer, TimeSpan age, CancellationToken ct)
    {
        var overdue = age >= LostAfter ? TinCheckCodes.Overdue : null;
        var code = answer == TinAnswer.Unrecognized ? TinCheckCodes.UnknownStatus : overdue;

        if (code is null || !profile.FlagPending(code))
        {
            return Task.CompletedTask;
        }

        return notifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "TIN check needs a look",
                "A check is still pending.",
                new Dictionary<string, string> { ["BowlerId"] = profile.BowlerId.ToString(), ["Reason"] = code }),
            ct);
    }
}

internal static partial class RefreshPendingTinChecksLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Refreshing the TIN check for bowler {BowlerId} failed.")]
    public static partial void LogTinRefreshFailed(
        this ILogger<RefreshPendingTinChecksJobHandler> logger, Exception exception, BowlerId bowlerId);
}