using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>Consent refresh and mail orders, for the button and the jobs. The caller holds the filing lock.</summary>
internal sealed class MailOrderer(AppDbContext db, IInformationReturnFiler filer, TimeProvider clock)
{
    /// <summary>Updates the tracked rows. The caller saves. A failed call changes nothing.</summary>
    public async Task RefreshConsentAsync(IReadOnlyList<TaxReturn> rows, CancellationToken ct)
    {
        foreach (var submission in rows.Where(row => row.RecordId is not null)
                     .GroupBy(row => row.SubmissionId!, StringComparer.Ordinal))
        {
            var reply = await filer.GetConsentAsync(
                submission.Key, [.. submission.Select(row => new VendorReturn(row.Id, row.RecordId!))], ct);

            if (reply.Outcome != FilerCallOutcome.Completed)
            {
                continue;
            }

            foreach (var row in submission)
            {
                if (reply.For(row.Id) is { Outcome: FilerReturnOutcome.Done, Value: { } value })
                {
                    row.RecordOnlineAccess(value.OnlineAccess, value.Consent, clock.GetUtcNow());
                }
            }
        }
    }

    /// <summary>
    /// Orders mail for rows that already passed <see cref="TaxReturn.RequestMail"/>. Saves that intent, calls once, and
    /// saves the answer. A row in <paramref name="wasUnclear"/> keeps its marker unless this order succeeds: the
    /// earlier one may have gone through.
    /// </summary>
    public async Task<MailOrderResult?> SendAsync(
        IReadOnlyList<TaxReturn> requested, IReadOnlySet<TaxReturnId> wasUnclear, CancellationToken ct)
    {
        if ((await db.SaveOrConflictAsync(ct)).IsError)
        {
            return null;
        }

        // Not the request token: a closed browser must not cancel an order mid-send.
        var reply = await filer.OrderMailAsync(
            [.. requested.Select(row => new VendorReturn(row.Id, row.RecordId!))], CancellationToken.None);

        List<TaxReturn> ordered = [];
        List<TaxReturn> notYet = [];
        List<TaxReturn> refused = [];
        List<TaxReturn> unknown = [];

        foreach (var row in requested)
        {
            if (reply.Outcome == FilerCallOutcome.Unknown)
            {
                unknown.Add(row);
                continue;
            }

            // Nothing reached TaxBandits, so this is not a refusal: no list, and the next run tries again.
            if (reply.Outcome is FilerCallOutcome.NotSent or FilerCallOutcome.RateLimited)
            {
                ClearUnlessUnclear(row, wasUnclear);
                continue;
            }

            var outcome = reply.Outcome == FilerCallOutcome.Completed ? reply.For(row.Id).Outcome : FilerReturnOutcome.Refused;

            switch (outcome)
            {
                case FilerReturnOutcome.Done:
                    row.ConfirmMailOrdered(clock.GetUtcNow());
                    ordered.Add(row);
                    continue;
                case FilerReturnOutcome.NotYetAllowed:
                    notYet.Add(row);
                    break;
                case FilerReturnOutcome.Refused:
                    refused.Add(row);
                    break;
                default:
                    unknown.Add(row);
                    continue;
            }

            ClearUnlessUnclear(row, wasUnclear);
        }

        // The vendor has answered. A conflict here leaves the marker set, which is the safe side.
        await db.SaveOrConflictAsync(CancellationToken.None);

        return new MailOrderResult(reply.Outcome, ordered, notYet, refused, unknown);
    }

    private static void ClearUnlessUnclear(TaxReturn row, IReadOnlySet<TaxReturnId> wasUnclear)
    {
        if (!wasUnclear.Contains(row.Id))
        {
            row.ClearMailRequest();
        }
    }
}