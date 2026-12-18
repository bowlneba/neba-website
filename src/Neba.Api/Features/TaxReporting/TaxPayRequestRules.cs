using FluentValidation;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxPayRequestRules
{
    // Type parameter names are unique on purpose (FeatureBoundaryTests).
    extension<TPayRequest>(IRuleBuilder<TPayRequest, decimal> rule)
    {
        public IRuleBuilderOptions<TPayRequest, decimal> IsPayAmount(string prefix)
            => rule.Must(amount => amount > 0 && amount <= TaxPayAmount.MaxAmount && decimal.Round(amount, 2) == amount)
                .WithErrorCode($"{prefix}.AmountInvalid")
                .WithMessage("Amount must be above zero, in whole cents, and at most 9,999,999.99.");
    }
}
