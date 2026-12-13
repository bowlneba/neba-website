using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// What came back from a send.
/// </summary>
internal sealed record TinSubmitResult(
    TinSubmitOutcome Outcome,
    string? SubmissionId = null,
    string? RecordId = null,
    TinAnswer Answer = TinAnswer.Pending,
    int? TriesLeft = null);
