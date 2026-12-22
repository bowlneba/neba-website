using FluentValidation;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal sealed class OilPatternInputValidator : AbstractValidator<OilPatternInput>
{
    public OilPatternInputValidator()
    {
        RuleFor(p => p.Name)
            .NotEmpty().WithErrorCode("OilPatternInput.NameRequired").WithMessage("Name is required.")
            .MaximumLength(63).WithErrorCode("OilPatternInput.NameTooLong").WithMessage("Name must be 63 characters or fewer.");

        RuleFor(p => p.Length)
            .GreaterThan(0).WithErrorCode("OilPatternInput.LengthMustBePositive").WithMessage("Length must be greater than zero.")
            .LessThanOrEqualTo(OilPattern.MaxLength).WithErrorCode("OilPatternInput.LengthTooLong").WithMessage("Length must be 60 feet or less.");

        RuleFor(p => p.Volume)
            .GreaterThan(0).WithErrorCode("OilPatternInput.VolumeMustBePositive").WithMessage("Volume must be greater than zero.")
            .LessThan(OilPattern.VolumeLimit).WithErrorCode("OilPatternInput.VolumeTooLarge").WithMessage("Volume must be below 100 mL.")
            .Must(value => decimal.Round(value, 3) == value).WithErrorCode("OilPatternInput.VolumeTooPrecise").WithMessage("Volume allows 3 decimal places.");

        RuleFor(p => p.LeftRatio)
            .GreaterThanOrEqualTo(0).WithErrorCode("OilPatternInput.LeftRatioInvalid").WithMessage("Left ratio must not be negative.")
            .LessThan(OilPattern.RatioLimit).WithErrorCode("OilPatternInput.LeftRatioTooLarge").WithMessage("Left ratio must be below 100.")
            .Must(value => decimal.Round(value, 2) == value).WithErrorCode("OilPatternInput.LeftRatioTooPrecise").WithMessage("Left ratio allows 2 decimal places.");

        RuleFor(p => p.RightRatio)
            .GreaterThanOrEqualTo(0).WithErrorCode("OilPatternInput.RightRatioInvalid").WithMessage("Right ratio must not be negative.")
            .LessThan(OilPattern.RatioLimit).WithErrorCode("OilPatternInput.RightRatioTooLarge").WithMessage("Right ratio must be below 100.")
            .Must(value => decimal.Round(value, 2) == value).WithErrorCode("OilPatternInput.RightRatioTooPrecise").WithMessage("Right ratio allows 2 decimal places.");

        RuleFor(p => p.KegelId)
            .NotEqual(Guid.Empty).WithErrorCode("OilPatternInput.KegelIdEmpty").WithMessage("Kegel ID must not be empty.")
            .When(p => p.KegelId.HasValue);
    }
}
