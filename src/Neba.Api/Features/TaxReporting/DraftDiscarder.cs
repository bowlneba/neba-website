using ErrorOr;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Discard for one draft or all of them. The caller holds the filing lock.</summary>
internal sealed class DraftDiscarder(
    AppDbContext db,
    VendorDraftChecker checker,
    ITaxFilingAuditLog audit,
    IBackgroundJobScheduler scheduler,
    TimeProvider clock)
{
    public async Task<ErrorOr<Deleted>> DiscardAsync(
        TaxFilingKey key, IReadOnlyList<TaxReturn> rows, FilingActor actor, CancellationToken ct)
    {
        // Not the request's token: a delete the vendor took must be saved even if the website has stopped waiting.
        var check = await checker.RemoveAsync(rows, CancellationToken.None);
        var now = clock.GetUtcNow();

        foreach (var row in check.Sent)
        {
            var marked = row.MarkSentOutside(now);
            if (marked.IsError)
            {
                return marked.Errors;
            }
        }

        TaxFiling? filing = null;

        if (check.Removed.Count > 0)
        {
            var created = TaxFiling.Create(
                TaxFilingKind.Discard, key.Form, key.TaxYear, actor,
                check.Removed.Count, check.Removed.Sum(row => row.Amounts.Total), now);

            if (created.IsError)
            {
                return created.Errors;
            }

            filing = created.Value;

            // Runs inside the request, and staff see the result, so nothing is owed an alert.
            filing.Start(now);
            filing.Complete(now);
            filing.MarkAlerted(now);
            db.TaxFilings.Add(filing);

            foreach (var row in check.Removed)
            {
                var discarded = row.Discard(filing, now);
                if (discarded.IsError)
                {
                    return discarded.Errors;
                }
            }
        }

        // The vendor has already acted, so a closed browser must not lose this.
        var saved = await db.SaveOrConflictAsync(CancellationToken.None);
        if (saved.IsError)
        {
            return saved.Errors;
        }

        if (filing is not null)
        {
            await audit.RecordFilingAsync(filing, CancellationToken.None);
        }

        if (check.Sent.Count > 0)
        {
            // The job sends the "found sent" alert and follows the status.
            scheduler.ScheduleStatusFollowUps();

            return TaxFilingRequestErrors.AlreadySent;
        }

        return check.Unconfirmed.Count > 0 ? TaxFilingRequestErrors.NotConfirmed : Result.Deleted;
    }
}