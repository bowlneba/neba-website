using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Fines;

internal static class FineRequestRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>Requires a 26-character ULID (structure only).</summary>
        public IRuleBuilderOptions<T, string> IsUlid(string label, string codePrefix)
            => rule.NotEmpty().WithErrorCode($"{codePrefix}Required").WithMessage($"{label} is required.")
                .Must(BowlerIdFormat.IsUlid).WithErrorCode($"{codePrefix}InvalidFormat").WithMessage($"{label} must be a 26-character ULID.");
    }

    extension<T>(IRuleBuilder<T, string?> rule)
    {
        /// <summary>As <c>IsUlid</c>, for a value that may be left out.</summary>
        public IRuleBuilderOptions<T, string?> IsUlidWhenGiven(string label, string codePrefix)
            => rule.Must(value => value is null || BowlerIdFormat.IsUlid(value))
                .WithErrorCode($"{codePrefix}InvalidFormat").WithMessage($"{label} must be a 26-character ULID.");
    }
}
