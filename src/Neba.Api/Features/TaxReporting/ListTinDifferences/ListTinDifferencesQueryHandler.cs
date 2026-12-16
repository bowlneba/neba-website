using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListTinDifferences;

internal sealed class ListTinDifferencesQueryHandler(AppDbContext db, SsnOnFile ssnOnFile)
    : IQueryHandler<ListTinDifferencesQuery, IReadOnlyCollection<TinDifferenceDto>>
{
    // Far above the bowlers who can differ at once: only those the website owns can.
    internal const int MaxRows = 500;

    public async Task<IReadOnlyCollection<TinDifferenceDto>> HandleAsync(
        ListTinDifferencesQuery query, CancellationToken cancellationToken)
    {
        var profiles = await db.BowlerTaxProfiles.AsNoTracking()
            .Include(profile => profile.Differences)
            .Where(profile => profile.Differences.Any())
            .OrderBy(profile => profile.BowlerId)
            .Take(MaxRows)
            .ToListAsync(cancellationToken);
        var ids = profiles.ConvertAll(profile => profile.BowlerId);

        var names = await db.Bowlers.AsNoTracking()
            .Where(bowler => ids.Contains(bowler.Id))
            .Select(bowler => new { bowler.Id, bowler.Name })
            .ToDictionaryAsync(bowler => bowler.Id, bowler => bowler.Name, cancellationToken);
        var withSsn = await ssnOnFile.BowlerIds
            .Where(id => ids.Contains(id))
            .ToHashSetAsync(cancellationToken);

        return [.. profiles
            .Select(profile => new TinDifferenceDto
            {
                BowlerId = profile.BowlerId,
                Name = names[profile.BowlerId],
                Status = TinStatusLabel.For(profile, withSsn.Contains(profile.BowlerId)),
                Fields = [.. profile.Differences
                    .OrderBy(difference => difference.Field.Value)
                    .Select(difference => difference.Field.Name)],
            })
            .OrderBy(item => item.Name.ToListName(), StringComparer.OrdinalIgnoreCase)];
    }
}