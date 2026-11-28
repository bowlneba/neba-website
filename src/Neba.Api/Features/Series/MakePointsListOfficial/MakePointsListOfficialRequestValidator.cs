using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.MakePointsListOfficial;

namespace Neba.Api.Features.Series.MakePointsListOfficial;

internal sealed class MakePointsListOfficialRequestValidator : Validator<MakePointsListOfficialRequest>
{
    public MakePointsListOfficialRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "MakePointsListOfficialRequest.Id");

        RuleFor(r => r.Official).NotNull()
            .WithErrorCode("MakePointsListOfficialRequest.OfficialRequired").WithMessage("Official is required.");

        RuleFor(r => r.Official.Version).GreaterThanOrEqualTo(0)
            .WithErrorCode("MakePointsListOfficialRequest.VersionInvalid").WithMessage("Version must be zero or more.")
            .When(r => r.Official is not null);
    }
}
