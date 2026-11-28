using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.RecomputePointsList;

namespace Neba.Api.Features.Series.RecomputePointsList;

internal sealed class RecomputePointsListRequestValidator : Validator<RecomputePointsListRequest>
{
    public RecomputePointsListRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "RecomputePointsListRequest.Id");

        RuleFor(r => r.Recomputation.Version).GreaterThanOrEqualTo(0)
            .WithErrorCode("RecomputePointsListRequest.VersionInvalid").WithMessage("Version must be zero or more.");
    }
}
