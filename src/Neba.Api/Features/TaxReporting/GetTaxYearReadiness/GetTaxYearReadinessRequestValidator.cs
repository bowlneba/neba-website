using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

internal sealed class GetTaxYearReadinessRequestValidator
    : Validator<GetTaxYearReadinessRequest>
{
    public GetTaxYearReadinessRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxYearReadinessRequest");
    }
}
