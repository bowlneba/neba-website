using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Series.CreatePointsListOverride;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series.CreatePointsListOverride;

internal sealed class CreatePointsListOverrideRequestValidator : Validator<CreatePointsListOverrideRequest>
{
    public CreatePointsListOverrideRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "CreatePointsListOverrideRequest.Id");
        RuleFor(r => r.PointsListOverride).NotNull()
            .WithErrorCode("CreatePointsListOverrideRequest.PointsListOverrideRequired").WithMessage("The override is required.");

        When(r => r.PointsListOverride is not null, () =>
        {
            RuleFor(r => r.PointsListOverride.BowlerId).IsUlid("Bowler ID", "CreatePointsListOverrideRequest.BowlerId");

            RuleFor(r => r.PointsListOverride.Kind)
                .Must(kind => kind is OverrideKindValues.Add or OverrideKindValues.Clear)
                .WithErrorCode("CreatePointsListOverrideRequest.KindInvalid").WithMessage("Kind must be Add (1) or Clear (2).");

            RuleFor(r => r.PointsListOverride.Points)
                .NotNull().WithErrorCode("CreatePointsListOverrideRequest.PointsRequired").WithMessage("Points are required to add a bowler.")
                .GreaterThan(0).WithErrorCode("CreatePointsListOverrideRequest.PointsInvalid").WithMessage("Points must be above zero.")
                .When(r => r.PointsListOverride.Kind == OverrideKindValues.Add);

            RuleFor(r => r.PointsListOverride.Reason)
                .NotEmpty().WithErrorCode("CreatePointsListOverrideRequest.ReasonRequired").WithMessage("A reason is required.")
                .MaximumLength(StageOverride.ReasonMaxLength).WithErrorCode("CreatePointsListOverrideRequest.ReasonTooLong")
                .WithMessage($"The reason must be {StageOverride.ReasonMaxLength} characters or fewer.");

            RuleFor(r => r.PointsListOverride.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("CreatePointsListOverrideRequest.VersionInvalid").WithMessage("Version must be zero or more.");
        });
    }
}