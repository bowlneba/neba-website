using FluentValidation;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments;

internal static class TournamentArtifactRequestRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        /// <summary>Requires a 26-character ULID (structure only).</summary>
        public IRuleBuilderOptions<T, string> IsUlid(string label, string codePrefix)
            => rule.NotEmpty().WithErrorCode($"{codePrefix}Required").WithMessage($"{label} is required.")
                .Must(BowlerIdFormat.IsUlid).WithErrorCode($"{codePrefix}InvalidFormat").WithMessage($"{label} must be a 26-character ULID.");
    }
}
