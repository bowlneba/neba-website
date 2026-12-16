using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record GetFilingReviewRequest
{
    public int Year { get; init; }

    public string Form { get; init; } = string.Empty;
}
