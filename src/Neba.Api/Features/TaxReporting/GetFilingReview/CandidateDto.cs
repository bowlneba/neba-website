using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record CandidateDto
{
    public required BowlerId BowlerId { get; init; }
    public required string BowlerName { get; init; }
    public required decimal TournamentPrizeMoney { get; init; }
    public required decimal SeriesPayouts { get; init; }
    public required decimal Pay { get; init; }
    public required decimal TotalAmount { get; init; }
    public required string TinStatus { get; init; }
    public required string MailingCheck { get; init; }
    public required string Delivery { get; init; }
    public required bool NeedsReason { get; init; }
    public required bool VerifyFirst { get; init; }
    public required IReadOnlyCollection<string> BlockReasons { get; init; }
}