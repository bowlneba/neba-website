using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.MarkTaxPayComplete;

namespace Neba.Api.Features.TaxReporting.MarkTaxPayComplete;

internal sealed class MarkTaxPayCompleteRequestValidator
    : Validator<MarkTaxPayCompleteRequest>
{
    public MarkTaxPayCompleteRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("MarkTaxPayCompleteRequest");
        RuleFor(r => r.Completion).NotNull()
            .WithErrorCode("MarkTaxPayCompleteRequest.CompletionRequired")
            .WithMessage("Completion is required.");
    }
}
