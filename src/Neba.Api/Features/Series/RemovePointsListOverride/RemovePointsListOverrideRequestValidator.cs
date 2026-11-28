using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Series.RemovePointsListOverride;

internal sealed class RemovePointsListOverrideRequestValidator : Validator<RemovePointsListOverrideRequest>
{
    public RemovePointsListOverrideRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "RemovePointsListOverrideRequest.Id");
        RuleFor(r => r.OverrideId).IsUlid("Override ID", "RemovePointsListOverrideRequest.OverrideId");

        RuleFor(r => r.Version)
            .NotNull().WithErrorCode("RemovePointsListOverrideRequest.VersionRequired").WithMessage("Version is required.")
            .GreaterThanOrEqualTo(0).WithErrorCode("RemovePointsListOverrideRequest.VersionInvalid").WithMessage("Version must be zero or more.");
    }
}
