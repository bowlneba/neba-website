using FluentValidation;

using Neba.Api.Contracts.Fines;

namespace Neba.Api.Features.Fines;

internal sealed class FineWaiverInputValidator
    : AbstractValidator<FineWaiverInput>
{
    public FineWaiverInputValidator()
    {
        RuleFor(input => input.Reason)
            .NotEmpty().WithErrorCode("FineWaiverInput.ReasonRequired").WithMessage("A reason is required.")
            .MaximumLength(FineLimits.MaxNoteLength)
            .WithErrorCode("FineWaiverInput.ReasonTooLong")
            .WithMessage($"The reason must be {FineLimits.MaxNoteLength} characters or fewer.");
    }
}