using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed class ListYearlyEarningsQueryHandler(YearlyEarningsReader reader)
    : IQueryHandler<ListYearlyEarningsQuery, PagedResult<YearlyEarningsListItemDto>>
{
    public async Task<PagedResult<YearlyEarningsListItemDto>> HandleAsync(
        ListYearlyEarningsQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var page = await reader.ListAsync(query.Year, threshold, query.Filter, query, cancellationToken);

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
                LeftOutReasons = [.. row.LeftOutReasons.Select(reason => reason.Name)]
            })],
            page.TotalItems);
    }
}
