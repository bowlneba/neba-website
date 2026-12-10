using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

internal sealed class GetTaxYearReadinessQueryHandler(TaxYearReadinessReader reader)
    : IQueryHandler<GetTaxYearReadinessQuery, TaxYearReadinessDto>
{
    public async Task<TaxYearReadinessDto> HandleAsync(GetTaxYearReadinessQuery query, CancellationToken cancellationToken)
    {
        var readiness = await reader.ReadAsync(query.Year, cancellationToken);

        return new TaxYearReadinessDto
        {
            Year = readiness.Year,
            IsReady = readiness.IsReady,
            Checks = [.. readiness.Checks.Select(check => new ReadinessCheckDto
            {
                Kind = check.Kind.Name,
                IsWarning = check.IsWarning,
                Message = check.Message,
                SubjectId = check.SubjectId,
                SubjectName = check.SubjectName,
                Details = [.. check.Details.Select(detail => new ReadinessDetailDto
                {
                    LegacyBowlerId = detail.LegacyBowlerId,
                    BowlerId = detail.BowlerId,
                    BowlerName = detail.BowlerName,
                    Step = detail.Step?.ToString(),
                    Reason = detail.Reason?.Name,
                    RowCount = detail.RowCount,
                    Date = detail.Date,
                    Amount = detail.Amount
                })]
            })]
        };
    }
}
