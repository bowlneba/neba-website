using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// What came back from looking for a request.
/// </summary>
internal sealed record TinLookupResult(
    TinLookupOutcome Outcome,
    string? SubmissionId = null,
    string? RecordId = null,
    TinAnswer Answer = TinAnswer.Pending);
