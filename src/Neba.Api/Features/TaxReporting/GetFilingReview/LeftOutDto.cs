using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record LeftOutDto(
    BowlerId BowlerId, string BowlerName, decimal TotalAmount, IReadOnlyCollection<string> LeftOutReasons);
