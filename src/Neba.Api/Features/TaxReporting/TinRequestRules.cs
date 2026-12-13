using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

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
    }
}
