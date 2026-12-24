using FastEndpoints;
using FluentValidation;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.WaiveFine;

namespace Neba.Api.Features.Fines.WaiveFine;

internal sealed class WaiveFineRequestValidator
    : Validator<WaiveFineRequest>
{
    public WaiveFineRequestValidator()
    {
        RuleFor(r => r.FineId).IsUlid("Fine ID", "WaiveFineRequest.FineId");

        RuleFor(r => r.Reason)
            .NotEmpty().WithErrorCode("WaiveFineRequest.ReasonRequired").WithMessage("A reason is required.")
            .MaximumLength(FineLimits.MaxNoteLength)
            .WithErrorCode("WaiveFineRequest.ReasonTooLong")
            .WithMessage($"The reason must be {FineLimits.MaxNoteLength} characters or fewer.");
    }
}
