using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed class GetTaxPayRequestValidator
    : Validator<GetTaxPayRequest>
{
    public GetTaxPayRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxPayRequest");
    }
}
