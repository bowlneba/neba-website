using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Fines.RecordFinePayment;

namespace Neba.Api.Features.Fines.RecordFinePayment;

internal sealed class RecordFinePaymentRequestValidator
    : Validator<RecordFinePaymentRequest>
{
    public RecordFinePaymentRequestValidator()
    {
        RuleFor(r => r.FineId).IsUlid("Fine ID", "RecordFinePaymentRequest.FineId");

        RuleFor(r => r.Payment)
            .NotNull().WithErrorCode("RecordFinePaymentRequest.PaymentRequired").WithMessage("Payment is required.")
            .SetValidator(new FinePaymentInputValidator());
    }
}