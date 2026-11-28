using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.MakeFinaleOfficial;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series.MakeFinaleOfficial;

internal sealed class MakeFinaleOfficialRequestValidator : Validator<MakeFinaleOfficialRequest>
{
    public MakeFinaleOfficialRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "MakeFinaleOfficialRequest.Id");

        RuleFor(r => r.Official).NotNull()
            .WithErrorCode("MakeFinaleOfficialRequest.OfficialRequired").WithMessage("Official is required.");

        When(r => r.Official is not null, () =>
        {
            RuleFor(r => r.Official.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("MakeFinaleOfficialRequest.VersionInvalid").WithMessage("Version must be zero or more.");

            When(r => r.Official.Amounts is not null, () =>
            {
                RuleFor(r => r.Official.Amounts!).Cascade(CascadeMode.Stop)
                    .Must(rows => rows.Count <= SeriesPayoutRules.MaxPosition)
                    .WithErrorCode("MakeFinaleOfficialRequest.TooManyRows").WithMessage($"At most {SeriesPayoutRules.MaxPosition} rows are allowed.")
                    .Must(rows => rows.Where(a => a is not null).DistinctBy(a => a.Position).Count() == rows.Count(a => a is not null))
                    .WithErrorCode("MakeFinaleOfficialRequest.DuplicatePosition").WithMessage("A position is listed more than once.");

                RuleForEach(r => r.Official.Amounts!).ValidPayoutAmount("MakeFinaleOfficialRequest");
            });
        });
    }
}
