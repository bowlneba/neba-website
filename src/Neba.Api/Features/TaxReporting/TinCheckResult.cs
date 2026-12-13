using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// How a check ended and where the bowler now stands.
/// </summary>
internal sealed record TinCheckResult(TinSubmitOutcome Outcome, TinStatus Status, int TriesLeft, DateTimeOffset? CanTryAgainAtUtc);
