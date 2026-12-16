using FluentValidation;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxFilingRequestRules
{
    // Type parameter names are unique on purpose (FeatureBoundaryTests).
    extension<TFilingRequest>(IRuleBuilder<TFilingRequest, string> rule)
    {
        public IRuleBuilderOptions<TFilingRequest, string> IsTaxForm(string prefix)
            => rule.Must(form => TaxFormValues.All.Contains(form))
                .WithErrorCode($"{prefix}.FormInvalid")
                .WithMessage("The form is not known.");

        public IRuleBuilderOptions<TFilingRequest, string> IsFilingRecordId(string prefix)
            => rule.Must(BowlerIdFormat.IsUlid)
                .WithErrorCode($"{prefix}.IdInvalid")
                .WithMessage("The ID must be a 26-character ULID.");
    }
}
