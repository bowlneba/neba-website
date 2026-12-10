using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListTaxYears;

internal sealed class ListTaxYearsQueryHandler(YearlyEarningsReader reader, TimeProvider timeProvider)
    : IQueryHandler<ListTaxYearsQuery, IReadOnlyCollection<TaxYearDto>>
{
    public async Task<IReadOnlyCollection<TaxYearDto>> HandleAsync(ListTaxYearsQuery query, CancellationToken cancellationToken)
    {
        var currentYear = TaxYear.Containing(timeProvider.GetUtcNow());
        var years = await reader.ListYearsAsync(currentYear, cancellationToken);

        return [.. years.Select(year => new TaxYearDto
        {
            Year = year.Year,
            ThresholdAmount = year.ThresholdAmount,
            IsCurrent = year.Year == currentYear
        })];
    }
}
