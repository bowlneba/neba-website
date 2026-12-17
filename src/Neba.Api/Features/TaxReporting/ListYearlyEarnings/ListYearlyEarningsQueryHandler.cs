using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed class ListYearlyEarningsQueryHandler(YearlyEarningsReader reader, AppDbContext db)
    : IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>
{
    public async Task<PagedResult<YearlyEarningsListItemDto>> HandleAsync(
        ListYearlyEarningsQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var page = await reader.ListAsync(query.Year, threshold, query.Filter, query.TinStatus, query, cancellationToken);
        var ids = page.Items.Select(row => row.BowlerId).ToList();
        var profiles = await db.BowlerTaxProfiles.AsNoTracking()
            .Include(profile => profile.Differences)
            .Where(profile => ids.Contains(profile.BowlerId))
            .ToDictionaryAsync(profile => profile.BowlerId, cancellationToken);

        return new PagedResult<YearlyEarningsListItemDto>(
            [.. page.Items.Select(row => new YearlyEarningsListItemDto
            {
                BowlerId = row.BowlerId,
                Name = row.Name,
                Total = row.Earnings.Total,
                TournamentPrizeMoney = row.Earnings.TournamentPrizeMoney,
                SeriesPayouts = row.Earnings.SeriesPayouts,
                IsAtOrOverThreshold = row.IsAtOrOverThreshold,
                HasSsnOnFile = row.HasSsnOnFile,
                LeftOutReasons = [.. row.LeftOutReasons.Select(reason => reason.Name)],
                TinStatus = TinStatusLabel.For(profiles.GetValueOrDefault(row.BowlerId), row.HasSsnOnFile),
                IsEighteenOrUnder = row.IsEighteenOrUnder,
                DiffersFromSoftware = profiles.GetValueOrDefault(row.BowlerId) is { Differences.Count: > 0 }
            })],
            page.TotalItems);
    }
}