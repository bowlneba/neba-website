using System.Diagnostics.CodeAnalysis;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class RefreshTaxReturnStatusJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    IInformationReturnFiler filer,
    TaxFilingAlerts alerts,
    IKeyedLockProvider locks,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock,
    ILogger<RefreshTaxReturnStatusJobHandler> logger)
    : IBackgroundJobHandler<RefreshTaxReturnStatusJob>
{
    private static readonly TimeSpan UnknownTooLong = TimeSpan.FromHours(24);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "One year's failure is logged and must not stop the rest; the next run tries again.")]
    public async Task ExecuteAsync(RefreshTaxReturnStatusJob job, CancellationToken cancellationToken)
    {
        using var held = await locks.TryAcquireAsync(
            RefreshTaxReturnStatusJob.RecurringJobId, TimeSpan.Zero, cancellationToken);

        if (held is null)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        await FailStuckFilingsAsync(cancellationToken);

        foreach (var key in await db.ListStatusKeysAsync(cancellationToken))
        {
            try
            {
                await RefreshAsync(key, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogTaxStatusRefreshFailed(exception.GetType().Name, key.Form.Name, key.TaxYear);
            }
        }

        db.ChangeTracker.Clear();
        await alerts.SendOwedAsync(cancellationToken);

        db.ChangeTracker.Clear();

        if (await db.HasStatusWorkAsync(cancellationToken)
            || await db.HasUnsettledFilingAsync(cancellationToken)
            || await db.HasOwedAlertsAsync(cancellationToken))
        {
            scheduler.WatchTaxReturnStatus();
        }
        else
        {
            scheduler.StopWatchingTaxReturnStatus();
        }
    }

    private async Task FailStuckFilingsAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var stuck = (await db.ListFilingsToSettleAsync(ct))
            .Where(filing => filing.IsStuck(now))
            .Select(filing => (filing.Id, Key: new TaxFilingKey(filing.Form, filing.TaxYear)))
            .ToList();

        foreach (var (id, key) in stuck)
        {
            // A running job holds this lock, so it is never failed under its feet.
            using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, ct);

            if (held is null)
            {
                continue;
            }

            db.ChangeTracker.Clear();
            var filing = await db.FindTaxFilingAsync(id, ct);

            if (filing?.IsStuck(clock.GetUtcNow()) == true)
            {
                filing.Fail(TaxFilingFailure.TimedOut, clock.GetUtcNow());
                await db.SaveOrConflictAsync(ct);
            }
        }
    }

    private async Task RefreshAsync(TaxFilingKey key, CancellationToken ct)
    {
        using var held = await filingLock.AcquireAsync(key, FilingLock.PollWait, ct);

        if (held is null)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var rows = await db.ListNeedingStatusAsync(key, ct);
        var unfinished = (await db.ListUnfinishedFilingIdsAsync(key, ct)).ToHashSet();
        List<TaxReturn> unrecognized = [];

        // A queued Prepare has not created these yet, so they are not lost.
        var lost = rows
            .Where(row => row.Status == TaxReturnStatus.Preparing && !unfinished.Contains(row.PreparedFilingId))
            .ToList();

        if (lost.Count > 0)
        {
            await RecoverAsync(key, lost, unrecognized, ct);
        }

        List<TaxReturn> saidGone = [];

        await ReadStatusesAsync(rows, saidGone, unrecognized, ct);

        if (saidGone.Count > 0)
        {
            await ConfirmGoneAsync(key, saidGone, unrecognized, ct);
        }

        if ((await db.SaveOrConflictAsync(CancellationToken.None)).IsError)
        {
            return;
        }

        await AlertOnRowsAsync(rows, unrecognized, ct);
    }

    private async Task ReadStatusesAsync(
        IReadOnlyList<TaxReturn> rows, List<TaxReturn> saidGone, List<TaxReturn> unrecognized, CancellationToken ct)
    {
        foreach (var submission in rows
                     .Where(row => row.Status != TaxReturnStatus.Preparing && row.RecordId is not null)
                     .GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            var reply = await filer.GetStatusAsync(
                submission.Key, [.. submission.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                continue;
            }

            foreach (var row in submission)
            {
                if (reply.For(row.Id) is not { Outcome: FilerReturnOutcome.Done, Value: { } status })
                {
                    continue;
                }

                // One status answer saying "deleted" is not enough: a wrong one would let this bowler be filed twice.
                if (row.Status == TaxReturnStatus.Filing && status.Filing == VendorFilingStatus.Deleted)
                {
                    saidGone.Add(row);
                }
                else if (!Apply(row, status))
                {
                    unrecognized.Add(row);
                }
            }
        }
    }

    private async Task AlertOnRowsAsync(
        IReadOnlyList<TaxReturn> rows, List<TaxReturn> unrecognized, CancellationToken ct)
    {
        var now = clock.GetUtcNow();

        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.UnknownStatus, unrecognized,
            "1099 status needs a look", "TaxBandits' answer could not be applied. Nothing was changed.", ct);

        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.Stuck,
            [.. rows.Where(row => (row.Status == TaxReturnStatus.Preparing || row.Status == TaxReturnStatus.Filing)
                && now - row.StatusChangedAtUtc >= UnknownTooLong)],
            "1099 result still unknown", "Check these returns in TaxBandits.", ct);

        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.MailFailed,
            [.. rows.Where(row => row.MailOrderedAtUtc is null
                && now - row.MailRequestedAtUtc >= TaxReturn.MailResultWait)],
            "1099 mail order not showing", "Check TaxBandits, then use Mail a copy again.", ct);
    }

    // A row is discarded only when the whole list was read and no longer shows its record.
    private async Task ConfirmGoneAsync(
        TaxFilingKey key, List<TaxReturn> saidGone, List<TaxReturn> unrecognized, CancellationToken ct)
    {
        var list = await filer.ListAsync(key.Form, key.TaxYear, ct);

        if (list.Outcome != FilerCallOutcome.Completed)
        {
            return;
        }

        var listed = list.Returns
            .Where(found => found.Filing != VendorFilingStatus.Deleted)
            .Select(found => found.RecordId)
            .ToHashSet(StringComparer.Ordinal);
        var now = clock.GetUtcNow();

        foreach (var row in saidGone)
        {
            row.RecordStatusCheck(now);

            if (listed.Contains(row.RecordId!))
            {
                unrecognized.Add(row);
            }
            else
            {
                row.DiscardDeletedAtVendor(now);
            }
        }
    }

    // For creates whose reply never arrived. A listed record is never taken as ours: PayeeRef belongs to the
    // recipient, later creates overwrite it, and the list shows no amount. Unknown drafts are deleted instead.
    private async Task RecoverAsync(
        TaxFilingKey key, List<TaxReturn> lost, List<TaxReturn> unrecognized, CancellationToken ct)
    {
        var overdue = lost.Where(row => row.CanAbandonLost(clock.GetUtcNow())).ToList();

        if (overdue.Count == 0)
        {
            return;
        }

        var list = await filer.ListAsync(key.Form, key.TaxYear, ct);

        // A partial list says nothing about what is missing.
        if (list.Outcome != FilerCallOutcome.Completed)
        {
            return;
        }

        var known = await db.ReadKnownRecordIdsAsync(key, ct);

        foreach (var row in overdue)
        {
            var bowlerId = row.BowlerId.ToString();
            var unknown = list.Returns
                .Where(found => string.Equals(found.PayeeReference, bowlerId, StringComparison.OrdinalIgnoreCase)
                    && !known.Contains(found.RecordId)
                    && found.Filing != VendorFilingStatus.Deleted)
                .ToList();

            if (unknown.Count == 0)
            {
                row.AbandonLost(clock.GetUtcNow());
            }
            else if (unknown.Exists(found => found.Filing != VendorFilingStatus.Draft))
            {
                // Something here may have been sent: delete nothing, and leave it to staff.
                unrecognized.Add(row);
            }
            else if (await DeleteUnknownDraftsAsync(key, row, unknown, ct))
            {
                row.DiscardAfterOrphanDelete(clock.GetUtcNow());
            }
        }
    }

    // True when every one is gone. One record a call, so each answer is unambiguous.
    private async Task<bool> DeleteUnknownDraftsAsync(
        TaxFilingKey key, TaxReturn row, List<FoundReturn> drafts, CancellationToken ct)
    {
        var allGone = true;

        foreach (var draft in drafts)
        {
            var reply = await filer.DeleteAsync(
                key.Form, key.TaxYear, draft.SubmissionId, [new VendorReturn(row.Id, draft.RecordId)], ct);

            allGone &= reply.Outcome == FilerCallOutcome.Completed
                && reply.For(row.Id).Outcome == FilerReturnOutcome.Done;
        }

        return allGone;
    }

    // False when the answer does not fit the row, which then stays as it is.
    private bool Apply(TaxReturn row, VendorReturnStatus status)
    {
        var now = clock.GetUtcNow();
        row.RecordStatusCheck(now);

        if (row.Status == TaxReturnStatus.Filing)
        {
            switch (status.Filing)
            {
                case VendorFilingStatus.Transmitted:
                    row.MarkFiled(now);
                    break;
                case VendorFilingStatus.Accepted:
                    row.MarkFiled(now);
                    row.Accept(now);
                    break;
                case VendorFilingStatus.Rejected:
                    row.MarkFiled(now);
                    row.Reject(status.Rejection?.Code, status.Rejection?.Field, now);
                    break;
                case VendorFilingStatus.Draft:
                    // A transmit may still be landing, so wait before calling it unsent.
                    if (now - row.StatusChangedAtUtc >= TaxReturn.RecoveryGrace)
                    {
                        row.RevertToPrepared(now);
                    }

                    return true;
                default:
                    return false;
            }
        }
        else if (row.Status == TaxReturnStatus.Filed)
        {
            switch (status.Filing)
            {
                case VendorFilingStatus.Transmitted:
                    break;
                case VendorFilingStatus.Accepted:
                    row.Accept(now);
                    break;
                case VendorFilingStatus.Rejected:
                    row.Reject(status.Rejection?.Code, status.Rejection?.Field, now);
                    break;
                case VendorFilingStatus.Draft:
                    // The send may not show yet, so wait a day before calling it unsent.
                    if (now - row.StatusChangedAtUtc >= TaxReturn.UnsentWait)
                    {
                        row.ReturnToPrepared(now);
                    }

                    return true;
                default:
                    return false;
            }
        }

        if (row.Status.IsSent)
        {
            row.RecordOnlineAccess(status.OnlineAccess, null, now);

            if (status.Mailing is { } mailing)
            {
                row.RecordMailingStatus(mailing, now);
            }
        }

        return true;
    }
}

internal static partial class RefreshTaxReturnStatusLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Refreshing {Form} status for {TaxYear} failed: {ExceptionType}.")]
    public static partial void LogTaxStatusRefreshFailed(
        this ILogger<RefreshTaxReturnStatusJobHandler> logger, string exceptionType, string form, int taxYear);
}