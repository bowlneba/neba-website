using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Fines.UndoFinePayment;

internal sealed class UndoFinePaymentRequestValidator
    : Validator<UndoFinePaymentRequest>
{
    public UndoFinePaymentRequestValidator()
    {
        RuleFor(r => r.FineId).IsUlid("Fine ID", "UndoFinePaymentRequest.FineId");

        RuleFor(r => r.Version)
            .NotNull().WithErrorCode("UndoFinePaymentRequest.VersionRequired").WithMessage("Version is required.");
    }
}