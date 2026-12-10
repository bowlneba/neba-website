using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxYear;

internal sealed class GetTaxYearQueryHandler(YearlyEarningsReader reader, TimeProvider timeProvider)
    : IQueryHandler<GetTaxYearQuery, TaxYearDetailDto>
{
    public async Task<TaxYearDetailDto> HandleAsync(GetTaxYearQuery query, CancellationToken cancellationToken)
    {
        var threshold = await reader.ReadThresholdAsync(query.Year, cancellationToken);
        var overview = await reader.SummarizeAsync(query.Year, threshold, cancellationToken);

        return new TaxYearDetailDto
        {
            Year = query.Year,
            ThresholdAmount = threshold?.Amount,
            IsCurrent = query.Year == TaxYear.Containing(timeProvider.GetUtcNow()),
            EarnerCount = overview.EarnerCount,
            AtOrOverCount = overview.AtOrOverCount,
            AtOrOverWithoutSsnCount = overview.AtOrOverWithoutSsnCount,
            LeftOutCount = overview.LeftOutCount,
            TotalEarnings = overview.TotalEarnings
        };
    }
}
