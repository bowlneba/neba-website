using FluentValidation;

using Neba.Api.Contracts.Fines;

namespace Neba.Api.Features.Fines;

internal sealed class FineTemplateInputValidator
    : AbstractValidator<FineTemplateInput>
{
    public FineTemplateInputValidator()
    {
        RuleFor(input => input.Name)
            .NotEmpty().WithErrorCode("FineTemplateInput.NameRequired").WithMessage("Name is required.")
            .MaximumLength(FineLimits.MaxNameLength)
            .WithErrorCode("FineTemplateInput.NameTooLong")
            .WithMessage($"Name must be {FineLimits.MaxNameLength} characters or fewer.");

        RuleFor(input => input.Description)
            .NotEmpty().WithErrorCode("FineTemplateInput.DescriptionRequired").WithMessage("Description is required.")
            .MaximumLength(FineLimits.MaxDescriptionLength)
            .WithErrorCode("FineTemplateInput.DescriptionTooLong")
            .WithMessage($"Description must be {FineLimits.MaxDescriptionLength} characters or fewer.");

        RuleFor(input => input.DefaultAmount)
            .GreaterThan(0).WithErrorCode("FineTemplateInput.DefaultAmountNotPositive").WithMessage("The default amount must be above $0.")
            .LessThanOrEqualTo(FineLimits.MaxAmount)
            .WithErrorCode("FineTemplateInput.DefaultAmountTooLarge")
            .WithMessage("The default amount must be at most $9,999.99.")
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithErrorCode("FineTemplateInput.DefaultAmountNotWholeCents")
            .WithMessage("The default amount must be in whole cents.");
    }
}
