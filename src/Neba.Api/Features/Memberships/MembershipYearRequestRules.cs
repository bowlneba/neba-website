using FluentValidation;

using Neba.Api.Contracts.Memberships;

namespace Neba.Api.Features.Memberships;

internal static class MembershipYearRequestRules
{
    // TRequest, not T: FeatureBoundaryTests matches IRuleBuilder<T, int> by its printed name, and would read this as a
    // call into TaxReporting's rule.
    extension<TRequest>(IRuleBuilder<TRequest, int> rule)
    {
        public IRuleBuilderOptions<TRequest, int> IsMembershipYear(string codePrefix)
            => rule.InclusiveBetween(MembershipYearBounds.MinYear, MembershipYearBounds.MaxYear)
                .WithErrorCode($"{codePrefix}.YearInvalid")
                .WithMessage($"Year must be between {MembershipYearBounds.MinYear} and {MembershipYearBounds.MaxYear}.");
    }
}
