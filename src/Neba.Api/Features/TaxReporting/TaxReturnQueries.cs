using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The return and filing loads the handlers and jobs share. Tracked unless the summary says otherwise.</summary>
internal static class TaxReturnQueries
{
    extension(AppDbContext db)
    {
        public Task<TaxReturn?> FindTaxReturnAsync(TaxReturnId id, CancellationToken ct)
            => db.TaxReturns.SingleOrDefaultAsync(taxReturn => taxReturn.Id == id, ct);

        /// <summary>Prepared and Error rows of one form and year: what "discard all" acts on.</summary>
        public Task<List<TaxReturn>> ListDiscardableAsync(TaxFilingKey key, CancellationToken ct)
            => db.InKey(key)
                .Where(taxReturn => taxReturn.Status == TaxReturnStatus.Prepared || taxReturn.Status == TaxReturnStatus.Error)
                .ToListAsync(ct);

        public Task<List<TaxReturn>> ListDraftsAsync(TaxFilingKey key, CancellationToken ct)
            => db.InKey(key)
                .Where(taxReturn => taxReturn.Status == TaxReturnStatus.Prepared)
                .ToListAsync(ct);

        /// <summary>The rows the Prepare job creates.</summary>
        public Task<List<TaxReturn>> ListToCreateAsync(TaxFilingId filingId, CancellationToken ct)
            => db.TaxReturns
                .Where(taxReturn => taxReturn.PreparedFilingId == filingId && taxReturn.Status == TaxReturnStatus.Preparing)
                .ToListAsync(ct);

        /// <summary>The drafts the File job sends.</summary>
        public Task<List<TaxReturn>> ListToTransmitAsync(TaxFilingId filingId, CancellationToken ct)
            => db.TaxReturns
                .Where(taxReturn => taxReturn.FiledFilingId == filingId && taxReturn.Status == TaxReturnStatus.Prepared)
                .ToListAsync(ct);

        /// <summary>Untracked: every return a filing touched, for its results.</summary>
        public Task<List<TaxReturn>> ListByFilingAsync(TaxFilingId filingId, CancellationToken ct)
            => db.TaxReturns
                .AsNoTracking()
                .Where(taxReturn => taxReturn.PreparedFilingId == filingId
                    || taxReturn.FiledFilingId == filingId
                    || taxReturn.DiscardedFilingId == filingId
                    || taxReturn.MailFilingId == filingId)
                .ToListAsync(ct);

        public Task<List<TaxFilingKey>> ListStatusKeysAsync(CancellationToken ct)
            => db.NeedingStatus().ToKeysAsync(ct);

        public Task<List<TaxReturn>> ListNeedingStatusAsync(TaxFilingKey key, CancellationToken ct)
            => db.NeedingStatus()
                .Where(taxReturn => taxReturn.Form == key.Form && taxReturn.TaxYear == key.TaxYear)
                .ToListAsync(ct);

        public Task<bool> HasStatusWorkAsync(CancellationToken ct)
            => db.NeedingStatus().AnyAsync(ct);

        /// <summary>Untracked: our record ids, so recovery never deletes one.</summary>
        public Task<HashSet<string>> ReadKnownRecordIdsAsync(TaxFilingKey key, CancellationToken ct)
            => db.InKey(key)
                .Where(taxReturn => taxReturn.RecordId != null)
                .Select(taxReturn => taxReturn.RecordId!)
                .ToHashSetAsync(StringComparer.Ordinal, ct);

        public Task<List<TaxFilingKey>> ListAwaitingConsentKeysAsync(CancellationToken ct)
            => db.AwaitingConsent().ToKeysAsync(ct);

        public Task<List<TaxReturn>> ListAwaitingConsentAsync(TaxFilingKey key, CancellationToken ct)
            => db.AwaitingConsent().InKey(key).ToListAsync(ct);

        public Task<List<TaxFilingKey>> ListNeedingMailKeysAsync(int latestDueTaxYear, CancellationToken ct)
            => db.NeedingMail(latestDueTaxYear).ToKeysAsync(ct);

        /// <summary>For the automatic order, through <paramref name="latestDueTaxYear"/>. Never an unclear one again.</summary>
        public Task<List<TaxReturn>> ListNeedingMailAsync(TaxFilingKey key, int latestDueTaxYear, CancellationToken ct)
            => db.NeedingMail(latestDueTaxYear).InKey(key).ToListAsync(ct);

        public Task<List<TaxFilingKey>> ListSentKeysAsync(CancellationToken ct)
            => db.Sent().ToKeysAsync(ct);

        /// <summary>Sent returns, for the daily earnings check.</summary>
        public Task<List<TaxReturn>> ListSentAsync(TaxFilingKey key, CancellationToken ct)
            => db.Sent().InKey(key).ToListAsync(ct);

        /// <summary>Rows that left the polled set, or changed, with an alert still owed.</summary>
        public Task<List<TaxReturn>> ListOwedAlertsAsync(CancellationToken ct)
            => db.OwedAlerts().ToListAsync(ct);

        public Task<bool> HasOwedAlertsAsync(CancellationToken ct)
            => db.OwedAlerts().AnyAsync(ct);

        /// <summary>Untracked. A Rejected row stops counting once the bowler has a newer one.</summary>
        public async Task<TaxReturnCounts> CountNeedingAttentionAsync(TaxFilingKey key, CancellationToken ct)
        {
            var rejected = await db.InKey(key)
                .CountAsync(
                    taxReturn => taxReturn.Status == TaxReturnStatus.Rejected
                        && !db.TaxReturns.Any(newer => newer.Form == taxReturn.Form
                            && newer.TaxYear == taxReturn.TaxYear
                            && newer.BowlerId == taxReturn.BowlerId
                            && EF.Property<int>(newer, ShadowIdConfiguration.DefaultPropertyName)
                                > EF.Property<int>(taxReturn, ShadowIdConfiguration.DefaultPropertyName)),
                    ct);

            var error = await db.InKey(key).CountAsync(taxReturn => taxReturn.Status == TaxReturnStatus.Error, ct);

            var changed = await db.InKey(key)
                .CountAsync(
                    taxReturn => (taxReturn.Status == TaxReturnStatus.Filed || taxReturn.Status == TaxReturnStatus.Accepted)
                        && taxReturn.EarningsChangedAtUtc != null,
                    ct);

            return new TaxReturnCounts(rejected, error, changed);
        }

        public Task<TaxFiling?> FindTaxFilingAsync(TaxFilingId id, CancellationToken ct)
            => db.TaxFilings.SingleOrDefaultAsync(filing => filing.Id == id, ct);

        /// <summary>Untracked: the newest Prepare or File still queued or running.</summary>
        public Task<TaxFiling?> FindUnfinishedFilingAsync(TaxFilingKey key, CancellationToken ct)
            => db.TaxFilings
                .AsNoTracking()
                .Where(filing => filing.Form == key.Form
                    && filing.TaxYear == key.TaxYear
                    && (filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                    && (filing.State == TaxFilingState.Queued || filing.State == TaxFilingState.Running))
                .OrderByDescending(filing => EF.Property<int>(filing, ShadowIdConfiguration.DefaultPropertyName))
                .FirstOrDefaultAsync(ct);

        /// <summary>The newest Prepare or File in any state, for the review page.</summary>
        public Task<TaxFiling?> FindLatestFilingAsync(TaxFilingKey key, CancellationToken ct)
            => db.TaxFilings
                .AsNoTracking()
                .Where(filing => filing.Form == key.Form
                    && filing.TaxYear == key.TaxYear
                    && (filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File))
                .OrderByDescending(filing => EF.Property<int>(filing, ShadowIdConfiguration.DefaultPropertyName))
                .FirstOrDefaultAsync(ct);

        /// <summary>Unfinished filings, and finished Prepare or File filings not yet reported.</summary>
        public Task<List<TaxFiling>> ListFilingsToSettleAsync(CancellationToken ct)
            => db.TaxFilings
                .Where(filing => filing.State == TaxFilingState.Queued
                    || filing.State == TaxFilingState.Running
                    || ((filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                        && filing.AlertedAtUtc == null))
                .ToListAsync(ct);

        public Task<bool> HasUnsettledFilingAsync(CancellationToken ct)
            => db.TaxFilings.AnyAsync(
                filing => filing.State == TaxFilingState.Queued
                    || filing.State == TaxFilingState.Running
                    || ((filing.Kind == TaxFilingKind.Prepare || filing.Kind == TaxFilingKind.File)
                        && filing.AlertedAtUtc == null),
                ct);

        /// <summary>Ids of the filings still queued or running for one form and year.</summary>
        public Task<List<TaxFilingId>> ListUnfinishedFilingIdsAsync(TaxFilingKey key, CancellationToken ct)
            => db.TaxFilings
                .Where(filing => filing.Form == key.Form && filing.TaxYear == key.TaxYear
                    && (filing.State == TaxFilingState.Queued || filing.State == TaxFilingState.Running))
                .Select(filing => filing.Id)
                .ToListAsync(ct);

        private IQueryable<TaxReturn> InKey(TaxFilingKey key)
            => db.TaxReturns.InKey(key);

        private IQueryable<TaxReturn> Sent()
            => db.TaxReturns.Where(taxReturn =>
                taxReturn.Status == TaxReturnStatus.Filed || taxReturn.Status == TaxReturnStatus.Accepted);

        private IQueryable<TaxReturn> NeedingMail(int latestDueTaxYear)
            => db.AwaitingConsent()
                .Where(taxReturn => taxReturn.TaxYear <= latestDueTaxYear && taxReturn.MailRequestedAtUtc == null);

        private IQueryable<TaxReturn> OwedAlerts()
            => db.TaxReturns.Where(taxReturn =>
                (taxReturn.Status == TaxReturnStatus.Rejected && taxReturn.RejectedAlertedAtUtc == null)
                || (taxReturn.SentOutsideAtUtc != null && taxReturn.FoundSentAlertedAtUtc == null)
                || (taxReturn.ResetAtUtc != null && taxReturn.ResetAlertedAtUtc == null));

        // Accepted rows stay while a mail order is unclear: only postal status settles it.
        private IQueryable<TaxReturn> NeedingStatus()
            => db.TaxReturns.Where(taxReturn => taxReturn.Status == TaxReturnStatus.Preparing
                || taxReturn.Status == TaxReturnStatus.Filing
                || taxReturn.Status == TaxReturnStatus.Filed
                || (taxReturn.Status == TaxReturnStatus.Accepted
                    && taxReturn.MailRequestedAtUtc != null
                    && taxReturn.MailOrderedAtUtc == null));

        // Copies TaxReturn.NeedsMail.
        private IQueryable<TaxReturn> AwaitingConsent()
            => db.TaxReturns.Where(taxReturn =>
                (taxReturn.Status == TaxReturnStatus.Filed || taxReturn.Status == TaxReturnStatus.Accepted)
                && taxReturn.DeliveryMethod == DeliveryMethod.OnlineAccess
                && taxReturn.ConsentStatus != ConsentStatus.Consented
                && taxReturn.MailOrderedAtUtc == null);
    }

    extension(IQueryable<TaxReturn> returns)
    {
        private IQueryable<TaxReturn> InKey(TaxFilingKey key)
            => returns.Where(taxReturn => taxReturn.Form == key.Form && taxReturn.TaxYear == key.TaxYear);

        private Task<List<TaxFilingKey>> ToKeysAsync(CancellationToken ct)
            => returns
                .Select(taxReturn => new TaxFilingKey(taxReturn.Form, taxReturn.TaxYear))
                .Distinct()
                .ToListAsync(ct);
    }
}