using FluentValidation;

using Neba.Api.Contracts.Fines;

namespace Neba.Api.Features.Fines;

internal sealed class BowlerFineInputValidator
    : AbstractValidator<BowlerFineInput>
{
    public BowlerFineInputValidator()
    {
        RuleFor(input => input.FineTemplateId).IsUlid("Fine", "BowlerFineInput.FineTemplateId");

        RuleFor(input => input.SquadId).IsUlidWhenGiven("Squad ID", "BowlerFineInput.SquadId");

        RuleFor(input => input.Amount)
            .GreaterThan(0).WithErrorCode("BowlerFineInput.AmountNotPositive").WithMessage("The amount must be above $0.")
            .LessThanOrEqualTo(FineLimits.MaxAmount)
            .WithErrorCode("BowlerFineInput.AmountTooLarge")
            .WithMessage("The amount must be at most $9,999.99.")
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithErrorCode("BowlerFineInput.AmountNotWholeCents")
            .WithMessage("The amount must be in whole cents.");

        RuleFor(input => input.Note)
            .MaximumLength(FineLimits.MaxNoteLength)
            .WithErrorCode("BowlerFineInput.NoteTooLong")
            .WithMessage($"Note must be {FineLimits.MaxNoteLength} characters or fewer.");
    }
}
