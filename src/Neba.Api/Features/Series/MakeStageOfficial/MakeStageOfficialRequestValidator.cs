using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.MakeStageOfficial;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series.MakeStageOfficial;

internal sealed class MakeStageOfficialRequestValidator : Validator<MakeStageOfficialRequest>
{
    public MakeStageOfficialRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "MakeStageOfficialRequest.Id");
        RuleFor(r => r.StageId).IsUlid("Stage ID", "MakeStageOfficialRequest.StageId");

        RuleFor(r => r.Official).NotNull()
            .WithErrorCode("MakeStageOfficialRequest.OfficialRequired").WithMessage("Official is required.");

        RuleFor(r => r.Official.Version).GreaterThanOrEqualTo(0)
            .WithErrorCode("MakeStageOfficialRequest.VersionInvalid").WithMessage("Version must be zero or more.")
            .When(r => r.Official is not null);

        When(r => r.Official?.Amounts is not null, () =>
        {
            RuleFor(r => r.Official.Amounts!).Cascade(CascadeMode.Stop)
                .Must(rows => rows.Count <= SeriesPayoutRules.MaxPosition)
                .WithErrorCode("MakeStageOfficialRequest.TooManyRows").WithMessage($"At most {SeriesPayoutRules.MaxPosition} rows are allowed.")
                .Must(rows => rows.Where(a => a is not null).DistinctBy(a => a.Position).Count() == rows.Count(a => a is not null))
                .WithErrorCode("MakeStageOfficialRequest.DuplicatePosition").WithMessage("A position is listed more than once.");

            RuleForEach(r => r.Official.Amounts!).ValidPayoutAmount("MakeStageOfficialRequest");
        });
    }
}