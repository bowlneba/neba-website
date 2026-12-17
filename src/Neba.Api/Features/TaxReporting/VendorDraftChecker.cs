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
                // Add to each list by name: Sonar (S2583) loses track of a list picked by a switch expression.
                switch (VendorStatus(status, row))
                {
                    case VendorFilingStatus.Draft:
                        drafts.Add(row);
                        break;
                    // Counted gone only once the list agrees, below.
                    case VendorFilingStatus.Deleted:
                        saidGone.Add(row);
                        break;
                    case VendorFilingStatus.Transmitted or VendorFilingStatus.Accepted or VendorFilingStatus.Rejected:
                        sent.Add(row);
                        break;
                    default:
                        unconfirmed.Add(row);
                        break;
                }
            }

            // Never call delete with no record ids: that could mean the whole submission.
            if (drafts.Count > 0)
            {
                await DeleteAsync(submission.Key, drafts, removed, unconfirmed, ct);
            }
        }

        if (saidGone.Count > 0)
        {
            await ConfirmGoneAsync(saidGone, removed, unconfirmed, ct);
        }

        return new VendorDraftCheck(removed, sent, unconfirmed);
    }

    // Null when the vendor gave no answer for this row.
    private static VendorFilingStatus? VendorStatus(FilerReply<VendorReturnStatus> status, TaxReturn row)
        => status.Outcome == FilerCallOutcome.Completed
            && status.For(row.Id) is { Outcome: FilerReturnOutcome.Done, Value: { } value }
                ? value.Filing
                : null;

    private async Task DeleteAsync(
        string submissionId, List<TaxReturn> drafts, List<TaxReturn> removed, List<TaxReturn> unconfirmed,
        CancellationToken ct)
    {
        var reply = await filer.DeleteAsync(
            drafts[0].Form, drafts[0].TaxYear, submissionId, ToVendor(drafts), ct);

        foreach (var row in drafts)
        {
            var done = reply.Outcome == FilerCallOutcome.Completed
                && reply.For(row.Id).Outcome == FilerReturnOutcome.Done;

            (done ? removed : unconfirmed).Add(row);
        }
    }

    // One list read covers them all: a call for each record would outlast the request.
    private async Task ConfirmGoneAsync(
        List<TaxReturn> saidGone, List<TaxReturn> removed, List<TaxReturn> unconfirmed, CancellationToken ct)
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

    private static List<VendorReturn> ToVendor(IEnumerable<TaxReturn> rows)
        => [.. rows.Select(row => new VendorReturn(row.Id, row.RecordId!))];
}