using ErrorOr;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Kegel;

namespace Neba.Api.Features.Tournaments;

internal static class KegelCheckResultMapping
{
    public static ErrorOr<IReadOnlyCollection<KegelWarning>> ToWarnings(this KegelCheckResult result)
        => result.Outcome switch
        {
            KegelCheckOutcome.NotFound => OilPatternErrors.KegelIdNotFound,
            KegelCheckOutcome.NotAPattern => OilPatternErrors.KegelIdNotAPattern,
            KegelCheckOutcome.NotChecked => new KegelWarning[] { new(OilPatternKegelWarningCodes.NotChecked) },
            KegelCheckOutcome.NameMismatch => new KegelWarning[] { new(OilPatternKegelWarningCodes.NameMismatch, result.KegelName) },
            _ => Array.Empty<KegelWarning>()
        };
}
