using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The bowlers "check all" would send: reportable, with an SSN, never verified, and with a try left.
/// </summary>
internal sealed class TinCheckCandidates(IEnumerable<ITaxFormAmountSource> sources, AppDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<BowlerId>> ListAsync(int year, CancellationToken ct)
    {
        // Each form on its own, then the union by bowler: only the ids and the SSN mark are used.
        Dictionary<BowlerId, TaxFormAmount> amounts = [];
        foreach (var form in TaxForm.List)
        {
            foreach (var (bowlerId, amount) in await sources.ReadReportableAsync(form, year, ct))
            {
                amounts.TryAdd(bowlerId, amount);
            }
        }

        var ids = amounts.Values.Where(amount => amount.HasSsnOnFile).Select(amount => amount.BowlerId).ToList();
        var profiles = await db.BowlerTaxProfiles.AsNoTracking()
            .Where(profile => ids.Contains(profile.BowlerId))
            .ToDictionaryAsync(profile => profile.BowlerId, ct);
        var now = clock.GetUtcNow();

        return [.. ids
            .Where(id => !profiles.TryGetValue(id, out var profile)
                || (profile.Status == TinStatus.Unverified && profile.TriesLeft(now) > 0))
            .OrderBy(id => id.Value)];
    }
}