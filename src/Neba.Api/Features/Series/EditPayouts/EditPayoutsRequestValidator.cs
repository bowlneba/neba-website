using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.EditPayouts;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series.EditPayouts;

internal sealed class EditPayoutsRequestValidator : Validator<EditPayoutsRequest>
{
    public EditPayoutsRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "EditPayoutsRequest.Id");

        RuleFor(r => r.Payouts).NotNull()
            .WithErrorCode("EditPayoutsRequest.PayoutsRequired").WithMessage("Payouts are required.");

        When(r => r.Payouts is not null, () =>
        {
            RuleFor(r => r.Payouts.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("EditPayoutsRequest.VersionInvalid").WithMessage("Version must be zero or more.");

            RuleFor(r => r.Payouts.Amounts).Cascade(CascadeMode.Stop)
                .NotEmpty().WithErrorCode("EditPayoutsRequest.AmountsRequired").WithMessage("Amounts are required.")
                .Must(rows => rows.Count <= SeriesPayoutRules.MaxPosition)
                .WithErrorCode("EditPayoutsRequest.TooManyRows").WithMessage($"At most {SeriesPayoutRules.MaxPosition} rows are allowed.")
                .Must(rows => rows.Where(a => a is not null).DistinctBy(a => a.Position).Count() == rows.Count(a => a is not null))
                .WithErrorCode("EditPayoutsRequest.DuplicatePosition").WithMessage("A position is listed more than once.");

            RuleForEach(r => r.Payouts.Amounts).ValidPayoutAmount("EditPayoutsRequest");
        });
    }
}
