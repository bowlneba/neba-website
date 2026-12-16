using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// The tax profile loads that the Software sync and the TIN checks share.
/// </summary>
internal static class TaxProfileQueries
{
    extension(AppDbContext db)
    {
        /// <summary>Tracked, with differences: the load for any write.</summary>
        public Task<BowlerTaxProfile?> FindTaxProfileAsync(BowlerId bowlerId, CancellationToken ct)
            => db.BowlerTaxProfiles
                .Include(profile => profile.Differences)
                .SingleOrDefaultAsync(profile => profile.BowlerId == bowlerId, ct);

        /// <summary>Tracked, with differences.</summary>
        public Task<Dictionary<BowlerId, BowlerTaxProfile>> FindTaxProfilesAsync(
            IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
            => db.BowlerTaxProfiles
                .Include(profile => profile.Differences)
                .Where(profile => bowlerIds.Contains(profile.BowlerId))
                .ToDictionaryAsync(profile => profile.BowlerId, ct);

        /// <summary>Which of these bowlers have an SSN the website owns.</summary>
        public Task<HashSet<BowlerId>> FindWebsiteOwnedAsync(IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
            => db.BowlerTaxProfiles
                .Where(profile => profile.Owner == NameOwner.Website && bowlerIds.Contains(profile.BowlerId))
                .Select(profile => profile.BowlerId)
                .ToHashSetAsync(ct);

        /// <summary>The SSN hash each bowler's profile belongs to, for the profiles that have one.</summary>
        public Task<Dictionary<BowlerId, string>> FindTaxProfileSsnHashesAsync(
            IReadOnlyCollection<BowlerId> bowlerIds, CancellationToken ct)
            => db.BowlerTaxProfiles
                .AsNoTracking()
                .Where(profile => profile.SsnHash != null && bowlerIds.Contains(profile.BowlerId))
                .ToDictionaryAsync(profile => profile.BowlerId, profile => profile.SsnHash!, ct);

        /// <summary>Bowlers whose legal name the Software no longer changes.</summary>
        public Task<List<int>> ListNameHeldLegacyIdsAsync(CancellationToken ct)
            => db.Bowlers
                .Where(bowler => bowler.LegacyId != null
                    && db.BowlerTaxProfiles.Any(profile => profile.BowlerId == bowler.Id && profile.Owner != NameOwner.Software))
                .Select(bowler => bowler.LegacyId!.Value)
                .ToListAsync(ct);

        public Task<List<int>> ListWebsiteOwnedLegacyIdsAsync(CancellationToken ct)
            => db.Bowlers
                .Where(bowler => bowler.LegacyId != null
                    && db.BowlerTaxProfiles.Any(profile => profile.BowlerId == bowler.Id && profile.Owner == NameOwner.Website))
                .Select(bowler => bowler.LegacyId!.Value)
                .ToListAsync(ct);
    }
}