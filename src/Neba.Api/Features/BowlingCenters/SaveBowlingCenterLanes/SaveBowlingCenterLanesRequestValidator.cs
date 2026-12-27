using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;
using Neba.Api.Features.BowlingCenters.Domain;

namespace Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

internal sealed class SaveBowlingCenterLanesRequestValidator
    : Validator<SaveBowlingCenterLanesRequest>
{
    public SaveBowlingCenterLanesRequestValidator()
    {
        RuleFor(r => r.CertificationNumber)
            .NotEmpty()
            .WithErrorCode("SaveBowlingCenterLanesRequest.CertificationNumberRequired")
            .WithMessage("Certification number is required.")
            .MaximumLength(6)
            .WithErrorCode("SaveBowlingCenterLanesRequest.CertificationNumberTooLong")
            .WithMessage("Certification number must be 6 characters or fewer.");

        RuleFor(r => r.Lanes)
            .NotNull()
            .WithErrorCode("SaveBowlingCenterLanesRequest.LanesRequired")
            .WithMessage("Lanes are required.");

        When(r => r.Lanes is not null, () =>
        {
            RuleFor(r => r.Lanes.Ranges)
                .NotEmpty()
                .WithErrorCode("SaveBowlingCenterLanesRequest.RangesRequired")
                .WithMessage("Enter at least one lane range.")
                .Must(ranges => ranges is null || ranges.Count <= LaneLimits.MaxRanges)
                .WithErrorCode("SaveBowlingCenterLanesRequest.TooManyRanges")
                .WithMessage($"A center can have at most {LaneLimits.MaxRanges} lane ranges.");

            // Child rules skip a null item, which would then fail in the endpoint.
            RuleForEach(r => r.Lanes.Ranges)
                .NotNull()
                .WithErrorCode("SaveBowlingCenterLanesRequest.RangeRequired")
                .WithMessage("A lane range is empty.");

            RuleForEach(r => r.Lanes.Ranges).ChildRules(range =>
            {
                range.RuleFor(x => x.StartLane)
                    .InclusiveBetween(1, LaneLimits.MaxLaneNumber)
                    .WithErrorCode("SaveBowlingCenterLanesRequest.StartLaneOutOfRange")
                    .WithMessage($"First lane must be from 1 to {LaneLimits.MaxLaneNumber}.");

                range.RuleFor(x => x.EndLane)
                    .InclusiveBetween(1, LaneLimits.MaxLaneNumber)
                    .WithErrorCode("SaveBowlingCenterLanesRequest.EndLaneOutOfRange")
                    .WithMessage($"Last lane must be from 1 to {LaneLimits.MaxLaneNumber}.");

                range.RuleFor(x => x.PinFallType)
                    .Must(value => PinFallType.List.Any(type => type.Value == value))
                    .WithErrorCode("SaveBowlingCenterLanesRequest.PinFallTypeUnknown")
                    .WithMessage("Choose a pin fall type.");
            });
        });
    }
}