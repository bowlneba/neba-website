using FluentValidation;

using Neba.Api.Contracts.Series;
using Neba.Api.Features.Series.Domain;

namespace Neba.Api.Features.Series;

internal static class SeriesPayoutAmountRules
{
    extension<T>(IRuleBuilderInitialCollection<T, SeriesPayoutAmountInput> rule)
    {
        /// <summary>Requires each row to be present with a position and an amount in range.</summary>
        public IRuleBuilderOptions<T, SeriesPayoutAmountInput> ValidPayoutAmount(string codePrefix)
            => rule
                .NotNull().WithErrorCode($"{codePrefix}.RowRequired").WithMessage("A row is empty.")
                .ChildRules(row =>
                {
                    row.RuleFor(a => a.Position).InclusiveBetween(1, SeriesPayoutRules.MaxPosition)
                        .WithErrorCode($"{codePrefix}.PositionInvalid")
                        .WithMessage($"A position must be from 1 to {SeriesPayoutRules.MaxPosition}.");

                    row.RuleFor(a => a.Amount).Must(SeriesPayoutRules.IsValidAmount)
                        .WithErrorCode($"{codePrefix}.AmountInvalid")
                        .WithMessage("An amount must be from 0 to 99,999.99 with at most two decimals.");
                });
    }
}
