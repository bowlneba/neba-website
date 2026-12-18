using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;

internal sealed class RemoveTaxPayAmountRequestValidator
    : Validator<RemoveTaxPayAmountRequest>
{
    public RemoveTaxPayAmountRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("RemoveTaxPayAmountRequest");
        RuleFor(r => r.BowlerId).IsTinBowlerId("RemoveTaxPayAmountRequest");
        RuleFor(r => r.Version).NotNull()
            .WithErrorCode("RemoveTaxPayAmountRequest.VersionRequired")
            .WithMessage("Version is required.");
    }
}
