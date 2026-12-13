using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

internal sealed class GetYearlyEarningsCountsQueryHandler(YearlyEarningsReader reader, TinCheckCandidates candidates)
    : IQueryHandler<GetYearlyEarningsCountsQuery, YearlyEarningsCountsDto>
{
    public async Task<YearlyEarningsCountsDto> HandleAsync(GetYearlyEarningsCountsQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var overview = await reader.SummarizeAsync(query.Year, threshold, cancellationToken);

        return new YearlyEarningsCountsDto
        {
            Year = query.Year,
            EarnerCount = overview.EarnerCount,
            AtOrOverCount = overview.AtOrOverCount,
            AtOrOverWithoutSsnCount = overview.AtOrOverWithoutSsnCount,
            LeftOutCount = overview.LeftOutCount,
            TinCheckableCount = (await candidates.ListAsync(query.Year, cancellationToken)).Count
        };
    }
}