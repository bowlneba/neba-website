using FastEndpoints;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed class GetFilingReviewRequestValidator
    : Validator<GetFilingReviewRequest>
{
    public GetFilingReviewRequestValidator()
    {
        RuleFor(r => r.Year).IsTaxYear("GetFilingReviewRequest");
        RuleFor(r => r.Form).IsTaxForm("GetFilingReviewRequest");
    }
}
