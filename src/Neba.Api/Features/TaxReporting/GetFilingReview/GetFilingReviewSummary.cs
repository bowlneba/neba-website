using FastEndpoints;

using Neba.Api.Contracts.TaxReporting.GetFilingReview;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewSummary
    : Summary<GetFilingReviewEndpoint>
{
    public GetFilingReviewSummary()
    {
        Summary = "Gets the filing review for a form and year.";
        Description = "Who can be prepared, who is blocked or left out, and each return. Requires Tax.ViewReadiness.";
        Response<FilingReviewResponse>(200, "The review.");
        Response(400, "The year or form is not valid.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing Tax.ViewReadiness.");
    }
}
