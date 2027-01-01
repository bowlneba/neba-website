using System.Diagnostics.CodeAnalysis;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.Api.Identity;

namespace Neba.Api.Features.TaxReporting.OrderRequiredMail;

[SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters",
    Justification = "Constructor parameters are injected services.")]
internal sealed class OrderRequiredMailJobHandler(
    AppDbContext db,
    FilingLock filingLock,
    MailOrderer orderer,
    TaxFilingAlerts alerts,
    ITaxFilingAuditLog audit,
    IKeyedLockProvider locks,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
    : IBackgroundJobHandler<OrderRequiredMailJob>
{
    public async Task ExecuteAsync(OrderRequiredMailJob job, CancellationToken cancellationToken)
    {
        // The daily and delayed runs must not order side by side.
        using var running = await locks.TryAcquireAsync(
            OrderRequiredMailJob.RecurringJobId, TimeSpan.Zero, cancellationToken);

        if (running is null)
        {
            return;
        }

        using var actor = AmbientActorContext.SetActor(TaxFilingActors.Automatic);

        var latestDue = LatestDueTaxYear(clock.GetUtcNow());
        var keys = await db.ListNeedingMailKeysAsync(latestDue, cancellationToken);

        foreach (var key in keys)
        {
            await OrderAsync(key, latestDue, cancellationToken);
        }

        db.ChangeTracker.Clear();
        await alerts.SendOwedAsync(cancellationToken);
    }

    private static int LatestDueTaxYear(DateTimeOffset now)
    {
        var lastYear = TaxYear.Containing(now) - 1;

        return TaxFilingCalendar.IsAutomaticMailDue(lastYear, now) ? lastYear : lastYear - 1;
    }

    private async Task OrderAsync(TaxFilingKey key, int latestDue, CancellationToken ct)
    {
        using var held = await filingLock.AcquireAsync(key, FilingLock.JobWait, ct);

        if (held is null)
        {
            return;
        }

        db.ChangeTracker.Clear();
        var rows = await db.ListNeedingMailAsync(key, latestDue, ct);

        // Consent first. A failed read leaves the stored "not consented", and mail is still ordered.
        await orderer.RefreshConsentAsync(rows, ct);
        var now = clock.GetUtcNow();

        List<TaxReturn> requested = [.. rows.Where(row => row.NeedsMail && !row.RequestMail(null, now).IsError)];

        if (requested.Count == 0)
        {
            await db.SaveOrConflictAsync(ct);

            return;
        }

        var result = await orderer.SendAsync(requested, new HashSet<TaxReturnId>(), ct);

        if (result is null)
        {
            return;
        }

        // Postal status settles the unclear ones.
        scheduler.WatchTaxReturnStatus();
        scheduler.ScheduleStatusFollowUps();

        if (result.Ordered.Count > 0)
        {
            await audit.RecordAutomaticMailAsync(
                key.Form, key.TaxYear, result.Ordered.Count, result.Ordered.Sum(row => row.Amounts.Total),
                CancellationToken.None);
            await alerts.SendMailOrderedAsync(key, result.Ordered.Count, ct);
        }

        // "Not yet" is retried without an alert. Refused, or no credit, is reported once per return.
        await alerts.SendReturnAlertAsync(
            TaxReturnAlert.MailFailed, result.Refused,
            "1099 mail order failed", "Check TaxBandits credit and these returns. The order is tried again daily.", ct);
    }
}