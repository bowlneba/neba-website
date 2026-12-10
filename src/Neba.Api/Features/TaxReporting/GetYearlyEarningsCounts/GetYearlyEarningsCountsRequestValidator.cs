using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;

internal sealed class GetYearlyEarningsCountsRequestValidator
    : Validator<GetYearlyEarningsCountsRequest>
{
    public GetYearlyEarningsCountsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetYearlyEarningsCountsRequest");
    }
}
