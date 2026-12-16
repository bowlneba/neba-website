using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record FilingReviewDto
{
    public required bool IsReady { get; init; }
    public required bool IsPrepareOpen { get; init; }
    public required IReadOnlyCollection<CandidateDto> Candidates { get; init; }
    public required IReadOnlyCollection<CandidateDto> Blocked { get; init; }
    public required IReadOnlyCollection<LeftOutDto> LeftOut { get; init; }
    public required IReadOnlyCollection<ReturnDto> Returns { get; init; }
    public LatestFilingDto? LatestFiling { get; init; }
}
