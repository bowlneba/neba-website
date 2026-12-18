using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;

internal sealed class GetTaxPayEntryCountRequestValidator
    : Validator<GetTaxPayEntryCountRequest>
{
    public GetTaxPayEntryCountRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetTaxPayEntryCountRequest");
    }
}
