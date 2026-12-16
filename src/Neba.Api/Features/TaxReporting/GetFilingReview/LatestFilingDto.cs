using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record LatestFilingDto(TaxFilingId Id, string Kind, string State, string? FailureCode);
