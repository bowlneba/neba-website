using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.SetTaxPayAmount;

namespace Neba.Api.Features.TaxReporting.SetTaxPayAmount;

internal sealed class SetTaxPayAmountRequestValidator
    : Validator<SetTaxPayAmountRequest>
{
    public SetTaxPayAmountRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("SetTaxPayAmountRequest");
        RuleFor(r => r.BowlerId).IsTinBowlerId("SetTaxPayAmountRequest");
        RuleFor(r => r.Pay).NotNull()
            .WithErrorCode("SetTaxPayAmountRequest.PayRequired")
            .WithMessage("Pay is required.");
        When(r => r.Pay is not null, () =>
            RuleFor(r => r.Pay.Amount).IsPayAmount("SetTaxPayAmountRequest"));
    }
}
