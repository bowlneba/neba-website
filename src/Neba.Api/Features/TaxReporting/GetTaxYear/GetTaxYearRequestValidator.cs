using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.GetTaxYear;

internal sealed class GetTaxYearRequestValidator
    : Validator<GetTaxYearRequest>
{
    public GetTaxYearRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxYearRequest");
    }
}
