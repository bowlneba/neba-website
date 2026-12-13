using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// What came back from asking for a request's status.
/// </summary>
internal sealed record TinStatusResult(TinLookupOutcome Outcome, TinAnswer Answer = TinAnswer.Pending);
