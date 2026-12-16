using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Database.Configurations;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>The one read behind the review, Prepare and File. Untracked and never cached.</summary>
internal sealed class FilingCandidateReader(
    AppDbContext db,
    TinProfiles profiles,
    IEnumerable<ITaxFormAmountSource> sources,
    IInformationReturnFiler filer)
{
    /// <summary>Reportable bowlers, left-out bowlers at or over the threshold, and anyone with a return.</summary>
    public async Task<IReadOnlyList<FilingCandidateRow>> ReadAsync(TaxForm form, int taxYear, CancellationToken ct)
    {
        var reportable = await sources.ReadReportableAsync(taxYear, ct);
        var leftOut = await sources.ReadLeftOutAsync(taxYear, ct);
        var returns = await ReadReturnsAsync(form, taxYear, ct);

        BowlerId[] ids = [.. reportable.Keys.Union(leftOut.Keys).Union(returns.Select(taxReturn => taxReturn.BowlerId))];

        return await BuildAsync(taxYear, ids, reportable, leftOut, returns, ct);
    }

    /// <summary>The same facts for these bowlers only. An unknown id has no row.</summary>
    public async Task<IReadOnlyList<FilingCandidateRow>> ReadAsync(
        TaxForm form, int taxYear, IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
    {
        var reportable = await sources.ReadReportableAsync(taxYear, ct);
        var leftOut = await sources.ReadLeftOutAsync(taxYear, ct);
        // Every return for the year: another bowler's live return decides SharesSsn.
        var returns = await ReadReturnsAsync(form, taxYear, ct);

        return await BuildAsync(taxYear, [.. bowlerIds.Distinct()], reportable, leftOut, returns, ct);
    }

    // Oldest first, so the last row for a bowler is the latest.
    private async Task<List<TaxReturn>> ReadReturnsAsync(TaxForm form, int taxYear, CancellationToken ct)
        => await db.TaxReturns
            .AsNoTracking()
            .Where(taxReturn => taxReturn.Form == form && taxReturn.TaxYear == taxYear)
            .OrderBy(taxReturn => EF.Property<int>(taxReturn, ShadowIdConfiguration.DefaultPropertyName))
            .ToListAsync(ct);

    private async Task<IReadOnlyList<FilingCandidateRow>> BuildAsync(
        int taxYear,
        BowlerId[] ids,
        IReadOnlyDictionary<BowlerId, TaxFormAmount> reportable,
        IReadOnlyDictionary<BowlerId, TaxFormAmount> leftOut,
        List<TaxReturn> returns,
        CancellationToken ct)
    {
        if (ids.Length == 0)
        {
            return [];
        }

        var bowlers = await db.Bowlers
            .AsNoTracking()
            .Where(bowler => ids.Contains(bowler.Id))
            .Select(bowler => new
            {
                bowler.Id,
                bowler.Name,
                bowler.Address,
                bowler.EmailAddress,
                bowler.AddressCannotBeVerified,
                bowler.IsDeceased,
            })
            .ToListAsync(ct);

        var tinProfiles = await db.BowlerTaxProfiles
            .AsNoTracking()
            .Where(profile => ids.Contains(profile.BowlerId))
            .Select(profile => new { profile.BowlerId, profile.Status, profile.PairHash })
            .ToDictionaryAsync(profile => profile.BowlerId, ct);

        // Present only for a bowler with an SSN on file.
        var fingerprints = await profiles.ReadFingerprintsAsync(ids, ct);

        var others = ids.Where(id => !reportable.ContainsKey(id) && !leftOut.ContainsKey(id)).ToArray();
        var otherTotals = await sources.ReadTotalsAsync(taxYear, others, ct);

        var latest = returns.GroupBy(taxReturn => taxReturn.BowlerId)
            .ToDictionary(group => group.Key, group => group.Last());
        var liveBySsn = returns.Where(taxReturn => taxReturn.Status.IsLive)
            .ToLookup(taxReturn => taxReturn.SsnHash, taxReturn => taxReturn.BowlerId, StringComparer.Ordinal);

        return [.. bowlers.Select(bowler =>
        {
            var amount = reportable.GetValueOrDefault(bowler.Id) ?? leftOut.GetValueOrDefault(bowler.Id);
            var fingerprint = fingerprints.GetValueOrDefault(bowler.Id);
            var profile = tinProfiles.GetValueOrDefault(bowler.Id);
            var reasons = LeftOutRules.ReasonsFor(bowler.IsDeceased, bowler.Address?.Country);

            var candidate = new FilingCandidate
            {
                BowlerId = bowler.Id,
                IsAtOrOverThreshold = amount is not null,
                IsLeftOut = reasons.Count > 0,
                HasSsnOnFile = fingerprint is not null,
                TinStatus = profile?.Status ?? TinStatus.Unverified,
                TinPairChanged = profile?.PairHash is { } stored
                    && fingerprint is not null
                    && !string.Equals(stored, fingerprint.PairHash, StringComparison.Ordinal),
                Name = filer.FormatRecipient(bowler.Name),
                Address = bowler.Address,
                AddressCannotBeVerified = bowler.AddressCannotBeVerified,
                Email = bowler.EmailAddress?.Value,
                Earnings = amount?.Earnings ?? otherTotals[bowler.Id],
                SsnHash = fingerprint?.SsnHash,
                SharesSsn = fingerprint is not null && liveBySsn[fingerprint.SsnHash].Any(holder => holder != bowler.Id),
            };

            return new FilingCandidateRow(candidate, bowler.Name, reasons, latest.GetValueOrDefault(bowler.Id));
        })];
    }
}
