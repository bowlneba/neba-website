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

        RuleFor(r => r.TournamentId).IsUlidWhenGiven("Tournament ID", "RecordFinePaymentRequest.TournamentId");

        RuleFor(r => r.SquadId).IsUlidWhenGiven("Squad ID", "RecordFinePaymentRequest.SquadId");

        RuleFor(r => r.PaidOn)
            .NotEmpty().WithErrorCode("RecordFinePaymentRequest.PaidOnRequired").WithMessage("The date paid is required.");
    }
}
