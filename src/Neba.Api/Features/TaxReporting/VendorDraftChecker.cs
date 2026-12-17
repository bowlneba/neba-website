using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The only caller of the vendor delete. The vendor deletes sent returns too, so it asks status first and deletes
/// only what the vendor says is a draft. The caller holds the filing lock and passes only Prepared and Error rows.
/// </summary>
internal sealed class VendorDraftChecker(IInformationReturnFiler filer)
{
    public async Task<VendorDraftCheck> RemoveAsync(IReadOnlyList<TaxReturn> rows, CancellationToken ct)
    {
        // A refused create left nothing at the vendor.
        List<TaxReturn> removed = [.. rows.Where(row => row.CanDiscard && row.RecordId is null)];
        List<TaxReturn> sent = [];
        List<TaxReturn> unconfirmed = [];
        List<TaxReturn> saidGone = [];

        foreach (var submission in rows.Where(row => row.CanDiscard && row.RecordId is not null)
                     .GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            var status = await filer.GetStatusAsync(submission.Key, ToVendor(submission), ct);
            List<TaxReturn> drafts = [];

            foreach (var row in submission)
            {
                var result = status.Outcome == FilerCallOutcome.Completed ? status.For(row.Id) : null;

                if (result is not { Outcome: FilerReturnOutcome.Done, Value: { } value })
                {
                    unconfirmed.Add(row);
                }
                else if (value.Filing == VendorFilingStatus.Draft)
                {
                    drafts.Add(row);
                }
                else if (value.Filing == VendorFilingStatus.Deleted)
                {
                    // Counted gone only once the list agrees, below.
                    saidGone.Add(row);
                }
                else if (value.Filing is VendorFilingStatus.Transmitted
                         or VendorFilingStatus.Accepted or VendorFilingStatus.Rejected)
                {
                    sent.Add(row);
                }
                else
                {
                    unconfirmed.Add(row);
                }
            }

            // Never call delete with no record ids: that could mean the whole submission.
            if (drafts.Count == 0)
            {
                continue;
            }

            var reply = await filer.DeleteAsync(
                drafts[0].Form, drafts[0].TaxYear, submission.Key, ToVendor(drafts), ct);

            foreach (var row in drafts)
            {
                var done = reply.Outcome == FilerCallOutcome.Completed
                    && reply.For(row.Id).Outcome == FilerReturnOutcome.Done;

                (done ? removed : unconfirmed).Add(row);
            }
        }

        // One list read covers them all: a call for each record would outlast the request.
        if (saidGone.Count > 0)
        {
            var list = await filer.ListAsync(saidGone[0].Form, saidGone[0].TaxYear, ct);
            var listed = list.Returns
                .Where(found => found.Filing != VendorFilingStatus.Deleted)
                .Select(found => found.RecordId)
                .ToHashSet(StringComparer.Ordinal);

            foreach (var row in saidGone)
            {
                var gone = list.Outcome == FilerCallOutcome.Completed && !listed.Contains(row.RecordId!);

                (gone ? removed : unconfirmed).Add(row);
            }
        }

        return new VendorDraftCheck(removed, sent, unconfirmed);
    }

    private static List<VendorReturn> ToVendor(IEnumerable<TaxReturn> rows)
        => [.. rows.Select(row => new VendorReturn(row.Id, row.RecordId!))];
}