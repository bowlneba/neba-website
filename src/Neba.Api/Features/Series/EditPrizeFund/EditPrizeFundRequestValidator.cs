using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series.EditPrizeFund;

internal sealed class EditPrizeFundRequestValidator : Validator<EditPrizeFundRequest>
{
    public EditPrizeFundRequestValidator()
    {
        RuleFor(r => r.Id).IsUlid("Series ID", "EditPrizeFundRequest.Id");

        RuleFor(r => r.PrizeFund).NotNull()
            .WithErrorCode("EditPrizeFundRequest.PrizeFundRequired").WithMessage("Prize fund is required.");

        When(r => r.PrizeFund is not null, () =>
        {
            RuleFor(r => r.PrizeFund.Version).GreaterThanOrEqualTo(0)
                .WithErrorCode("EditPrizeFundRequest.VersionInvalid").WithMessage("Version must be zero or more.");

            RuleFor(r => r.PrizeFund.Amounts).Cascade(CascadeMode.Stop)
                .NotNull().WithErrorCode("EditPrizeFundRequest.AmountsRequired").WithMessage("Amounts are required.")
                .Must(rows => rows.Count <= SeriesPayoutRules.MaxPosition)
                .WithErrorCode("EditPrizeFundRequest.TooManyRows").WithMessage($"At most {SeriesPayoutRules.MaxPosition} rows are allowed.")
                .Must(rows => rows.Where(a => a is not null).DistinctBy(a => a.Position).Count() == rows.Count(a => a is not null))
                .WithErrorCode("EditPrizeFundRequest.DuplicatePosition").WithMessage("A position is listed more than once.");

            RuleForEach(r => r.PrizeFund.Amounts)
                .NotNull().WithErrorCode("EditPrizeFundRequest.RowRequired").WithMessage("A row is empty.")
                .ChildRules(row =>
                {
                    row.RuleFor(a => a.Position).InclusiveBetween(1, SeriesPayoutRules.MaxPosition)
                        .WithErrorCode("EditPrizeFundRequest.PositionInvalid")
                        .WithMessage($"A position must be from 1 to {SeriesPayoutRules.MaxPosition}.");

                    row.RuleFor(a => a.Amount).Must(SeriesPayoutRules.IsValidAmount)
                        .WithErrorCode("EditPrizeFundRequest.AmountInvalid")
                        .WithMessage("An amount must be from 0 to 99,999.99 with at most two decimals.");
                });
        });
    }
}
