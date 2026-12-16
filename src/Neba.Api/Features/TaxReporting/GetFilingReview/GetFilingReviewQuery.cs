using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record GetFilingReviewQuery(TaxForm Form, int TaxYear) : IQuery<FilingReviewDto>;
