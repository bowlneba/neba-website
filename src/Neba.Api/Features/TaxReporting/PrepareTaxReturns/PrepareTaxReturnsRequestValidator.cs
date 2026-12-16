using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.PrepareTaxReturns;

internal sealed class PrepareTaxReturnsRequestValidator
    : Validator<PrepareTaxReturnsRequest>
{
    private const string Prefix = "PrepareTaxReturnsRequest";

    public PrepareTaxReturnsRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear(Prefix);
        RuleFor(r => r.Form).IsTaxForm(Prefix);

        RuleFor(r => r.Preparation)
            .NotNull()
            .WithErrorCode($"{Prefix}.PreparationRequired")
            .WithMessage("The preparation is required.");

        When(r => r.Preparation is not null, () =>
        {
            RuleFor(r => r.Preparation.OverrideReasons)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithErrorCode($"{Prefix}.ReasonsRequired")
                .WithMessage("The list of reasons is required.")
                .Must(reasons => reasons.All(reason => reason is not null)
                    && reasons.Select(reason => reason.BowlerId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == reasons.Count)
                .WithErrorCode($"{Prefix}.ReasonsRepeated")
                .WithMessage("Give one reason per bowler.");

            RuleForEach(r => r.Preparation.OverrideReasons).ChildRules(reason =>
            {
                reason.RuleFor(x => x.BowlerId).IsFilingRecordId(Prefix);
                reason.RuleFor(x => x.Reason)
                    .NotEmpty()
                    .WithErrorCode($"{Prefix}.ReasonRequired")
                    .WithMessage("A reason is required.")
                    .MaximumLength(TaxReturn.MaxAddressReasonLength)
                    .WithErrorCode($"{Prefix}.ReasonTooLong")
                    .WithMessage("The reason must be 500 characters or fewer.");
            });
        });
    }
}
