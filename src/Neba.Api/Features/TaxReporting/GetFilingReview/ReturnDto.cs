using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;

namespace Neba.Api.Features.TaxReporting.GetFilingReview;

internal sealed record ReturnDto
{
    public required TaxReturnId Id { get; init; }
    public required BowlerId BowlerId { get; init; }
    public required string BowlerName { get; init; }
    public required string Status { get; init; }
    public required decimal TotalAmount { get; init; }
    public required decimal Pay { get; init; }
    public required string Delivery { get; init; }
    public string? OnlineAccessStatus { get; init; }
    public string? ConsentStatus { get; init; }
    public string? MailedCopyStatus { get; init; }
    public DateTimeOffset? MailOrderedAtUtc { get; init; }
    public required bool IsOutOfDate { get; init; }
    public required IReadOnlyCollection<string> OutOfDateReasons { get; init; }
    public decimal? CurrentTotalAmount { get; init; }
    public decimal? CurrentTournamentPrizeMoney { get; init; }
    public decimal? CurrentSeriesPayouts { get; init; }
    public decimal? CurrentPay { get; init; }
    public DateTimeOffset? MailRequestedAtUtc { get; init; }
    public required bool NeedsCorrection { get; init; }
    public required bool CanDiscard { get; init; }
    public required bool CanOrderMail { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorField { get; init; }
}