using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TinRequestRules
{
    // Type parameter names are unique on purpose (FeatureBoundaryTests).
    extension<TTinRequest>(IRuleBuilder<TTinRequest, string> rule)
    {
        public IRuleBuilderOptions<TTinRequest, string> IsTinBowlerId(string prefix)
            => rule.Must(BowlerIdFormat.IsUlid)
                .WithErrorCode($"{prefix}.BowlerIdInvalid")
                .WithMessage("Bowler ID must be a 26-character ULID.");

        public IRuleBuilderOptions<TTinRequest, string> IsTinReason(string prefix)
            => rule.NotEmpty()
                .WithErrorCode($"{prefix}.ReasonRequired")
                .WithMessage("A reason is required.")
                .MaximumLength(BowlerTaxHistoryEntry.MaxReasonLength)
                .WithErrorCode($"{prefix}.ReasonTooLong")
                .WithMessage("The reason must be 500 characters or fewer.");
    }
}
