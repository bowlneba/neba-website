using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// Staff alerts: ids, form, year, counts and codes only. Sends, then stamps, so a failed post is sent again. Never
/// throws for a failed post. Used by jobs only.
/// </summary>
internal sealed class TaxFilingAlerts(
    AppDbContext db,
    IKeyedLockProvider locks,
    IManualInterventionNotifier notifier,
    TimeProvider clock,
    ILogger<TaxFilingAlerts> logger)
{
    // Ten lines fit one Discord field, so no line is cut and then stamped as sent.
    private const int PerAlert = 10;

    private const string LockName = "tax-filing-alerts";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);

    /// <summary>Everything that can be read from saved state. Call after saving.</summary>
    public async Task SendOwedAsync(CancellationToken ct)
    {
        using var held = await locks.TryAcquireAsync(LockName, LockWait, ct);

        if (held is null)
        {
            return;
        }

        var filings = await db.TaxFilings
            .Where(filing => filing.AlertedAtUtc == null
                && (filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                && (filing.State == TaxFilingState.Completed || filing.State == TaxFilingState.Failed))
            .ToListAsync(ct);

        foreach (var filing in filings)
        {
            await SendFilingAsync(filing, ct);
        }

        var owed = await db.ListOwedAlertsAsync(ct);

        await SendOnceAsync(
            TaxReturnAlert.Rejected, [.. owed.Where(row => row.Status == TaxReturnStatus.Rejected)],
            "1099 rejected by the IRS", "Fix the record, then prepare again.", ct);

        await SendOnceAsync(
            TaxReturnAlert.FoundSent, [.. owed.Where(row => row.SentOutsideAtUtc is not null)],
            "1099 draft was already sent", "It was sent from TaxBandits. It was not deleted.", ct);

        await SendOnceAsync(
            TaxReturnAlert.Reset, [.. owed.Where(row => row.ResetAtUtc is not null && row.Status == TaxReturnStatus.Discarded)],
            "1099 draft removed", "TaxBandits no longer holds it. Prepare again.", ct);

        await SendOnceAsync(
            TaxReturnAlert.Reset, [.. owed.Where(row => row.ResetAtUtc is not null && row.Status != TaxReturnStatus.Discarded)],
            "1099 was not sent", "TaxBandits still showed a draft after a day. Check it and send again.", ct);

        var changed = await db.TaxReturns
            .Where(row => (row.Status == TaxReturnStatus.Filed || row.Status == TaxReturnStatus.Accepted)
                && row.EarningsChangedAtUtc != null
                && row.EarningsChangedAlertedAtUtc == null)
            .ToListAsync(ct);

        await SendRowsAsync(
            changed, "Earnings changed after filing", "Correct these returns in TaxBandits.",
            row => row.MarkEarningsAlerted(clock.GetUtcNow()), ct);
    }

    /// <summary>One condition on tracked returns, once each.</summary>
    public async Task SendReturnAlertAsync(
        TaxReturnAlert alert, IReadOnlyCollection<TaxReturn> rows, string title, string body, CancellationToken ct)
    {
        if (rows.Count == 0)
        {
            return;
        }

        using var held = await locks.TryAcquireAsync(LockName, LockWait, ct);

        // A later run finds the condition again.
        if (held is null)
        {
            return;
        }

        // Another job may have stamped these since they were read.
        foreach (var row in rows)
        {
            await db.Entry(row).ReloadAsync(ct);
        }

        await SendOnceAsync(alert, rows, title, body, ct);
    }

    // The caller holds the alerts lock, which is not reentrant.
    private Task SendOnceAsync(
        TaxReturnAlert alert, IReadOnlyCollection<TaxReturn> rows, string title, string body, CancellationToken ct)
        => SendRowsAsync(
            [.. rows.Where(row => !row.IsAlerted(alert))], title, body,
            row => row.MarkAlerted(alert, clock.GetUtcNow()), ct);

    public async Task SendMailOrderedAsync(TaxFilingKey key, int count, CancellationToken ct)
    {
        // Nothing stamps this one, so it is posted even if the lock is not free.
        using var held = await locks.TryAcquireAsync(LockName, LockWait, ct);

        await TryPostAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Info,
                "1099 copies ordered by mail",
                "Bowlers who had not agreed to online delivery.",
                new Dictionary<string, string>
                {
                    ["Form"] = key.Form.Name,
                    ["TaxYear"] = key.TaxYear.ToString(CultureInfo.InvariantCulture),
                    ["Count"] = count.ToString(CultureInfo.InvariantCulture),
                }),
            ct);
    }

    private async Task SendFilingAsync(TaxFiling filing, CancellationToken ct)
    {
        var rows = await db.ListByFilingAsync(filing.Id, ct);
        var refused = rows.Where(row => row.Status == TaxReturnStatus.Error
                && (filing.Kind != TaxFilingKind.Prepare || row.PreparedFilingId == filing.Id))
            .ToList();

        // A clean Prepare needs no post, only the stamp.
        if (filing.Kind == TaxFilingKind.File || filing.State == TaxFilingState.Failed || refused.Count > 0)
        {
            var failed = filing.State == TaxFilingState.Failed;
            var fields = new Dictionary<string, string>
            {
                ["FilingId"] = filing.Id.ToString(),
                ["Form"] = filing.Form.Name,
                ["TaxYear"] = filing.TaxYear.ToString(CultureInfo.InvariantCulture),
                ["Returns"] = filing.ReturnCount.ToString(CultureInfo.InvariantCulture),
                ["By"] = filing.RequestedBy,
            };

            if (failed)
            {
                fields["Failure"] = filing.FailureCode!.Name;
            }

            if (refused.Count > 0)
            {
                fields["Refused"] = DiscordFieldFormatter.JoinLines(
                    [.. refused.Select(row => $"{row.BowlerId}: {row.ErrorCode} {row.ErrorField}")]);
            }

            var alert = new DiscordAlert(
                failed || refused.Count > 0 ? DiscordAlertSeverity.Warning : DiscordAlertSeverity.Info,
                (failed, filing.Kind == TaxFilingKind.File) switch
                {
                    (true, _) => "1099 filing action failed",
                    (false, true) => "1099 returns sent",
                    _ => "TaxBandits refused 1099 drafts",
                },
                filing.FailureCode == TaxFilingFailure.NoCredit ? "Add TaxBandits credit and try again." : "See the 1099 Filing page.",
                fields);

            if (!await TryPostAsync(alert, ct))
            {
                return;
            }
        }

        filing.MarkAlerted(clock.GetUtcNow());

        if ((await db.SaveOrConflictAsync(ct)).IsError)
        {
            // Still tracked as changed, it would fail every later save in this run.
            db.Entry(filing).State = EntityState.Detached;
        }
    }

    private async Task SendRowsAsync(
        IReadOnlyCollection<TaxReturn> rows, string title, string body, Action<TaxReturn> stamp, CancellationToken ct)
    {
        foreach (var batch in rows.Chunk(PerAlert))
        {
            var lines = batch.Select(row =>
                $"{row.Form.Name} {row.TaxYear} return {row.Id} bowler {row.BowlerId} {row.ErrorCode}".TrimEnd());

            var posted = await TryPostAsync(
                new DiscordAlert(
                    DiscordAlertSeverity.Warning, title, body,
                    new Dictionary<string, string> { ["Returns"] = DiscordFieldFormatter.JoinLines([.. lines]) }),
                ct);

            if (!posted)
            {
                return;
            }

            foreach (var row in batch)
            {
                stamp(row);
            }

            // A lost stamp means the post repeats, which is the safe side.
            if ((await db.SaveOrConflictAsync(ct)).IsError)
            {
                // Still tracked as changed, these would fail every later save in this run.
                foreach (var row in batch)
                {
                    db.Entry(row).State = EntityState.Detached;
                }
            }
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types",
        Justification = "A failed post is logged and sent again by a later run; it must not fail a filing job.")]
    private async Task<bool> TryPostAsync(DiscordAlert alert, CancellationToken ct)
    {
        try
        {
            await notifier.NotifyAsync(alert, ct);

            return true;
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogTaxFilingAlertFailed(exception.GetType().Name, alert.Title);

            return false;
        }
    }
}

internal static partial class TaxFilingAlertsLogMessages
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Posting the tax filing alert {Title} failed: {ExceptionType}.")]
    public static partial void LogTaxFilingAlertFailed(
        this ILogger<TaxFilingAlerts> logger, string exceptionType, string title);
}