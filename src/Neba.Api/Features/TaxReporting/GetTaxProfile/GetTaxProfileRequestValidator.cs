using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed class GetTaxProfileRequestValidator
    : Validator<GetTaxProfileRequest>
{
    public GetTaxProfileRequestValidator()
        => RuleFor(r => r.BowlerId).IsTinBowlerId("GetTaxProfileRequest");
}
