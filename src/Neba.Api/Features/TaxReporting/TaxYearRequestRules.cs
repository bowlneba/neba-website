using FluentValidation;

using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxYearRequestRules
{
    extension<T>(IRuleBuilder<T, int> rule)
    {
        /// <summary>Requires a year the threshold table accepts (structure only).</summary>
        public IRuleBuilderOptions<T, int> IsTaxYear(string codePrefix)
            => rule.InclusiveBetween(TaxYear.MinYear, TaxYear.MaxYear)
                .WithErrorCode($"{codePrefix}.YearInvalid")
                .WithMessage($"Year must be between {TaxYear.MinYear} and {TaxYear.MaxYear}.");
    }
}
