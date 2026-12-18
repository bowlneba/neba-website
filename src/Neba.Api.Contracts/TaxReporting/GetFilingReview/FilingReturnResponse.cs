using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>A bowler's latest return.</summary>
public sealed record FilingReturnResponse
{
    /// <summary>The return.</summary>
    /// <example>01000000000000000000000003</example>
    public required string ReturnId { get; init; }

    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Smith, Pat</example>
    public required string BowlerName { get; init; }

    /// <summary>The return's status.</summary>
    /// <example>filed</example>
    public required string Status { get; init; }

    /// <summary>The amount on the return.</summary>
    /// <example>2500.00</example>
    [PrivateData]
    public required decimal TotalAmount { get; init; }

    /// <summary>Pay for work. Zero on a 1099-MISC.</summary>
    /// <example>0.00</example>
    [PrivateData]
    public required decimal Pay { get; init; }

    /// <summary>How the bowler gets their copy.</summary>
    /// <example>onlineAccess</example>
    public required string Delivery { get; init; }

    /// <summary>Where the online copy stands.</summary>
    /// <example>emailSent</example>
    public string? OnlineAccessStatus { get; init; }

    /// <summary>Whether they agreed to get it online.</summary>
    /// <example>notYetConsented</example>
    public string? ConsentStatus { get; init; }

    /// <summary>Where the mailed copy stands.</summary>
    /// <example>initiated</example>
    public string? MailedCopyStatus { get; init; }

    /// <summary>When a mailed copy was ordered.</summary>
    /// <example>2027-01-25T14:00:00+00:00</example>
    public DateTimeOffset? MailOrderedAtUtc { get; init; }

    /// <summary>A draft that File would refuse.</summary>
    /// <example>false</example>
    public required bool IsOutOfDate { get; init; }

    /// <summary>What changed since the draft was made.</summary>
    /// <example>["amount"]</example>
    public required IReadOnlyCollection<string> OutOfDateReasons { get; init; }

    /// <summary>Earnings now. Set when the draft or sent return no longer matches them.</summary>
    /// <example>2750.00</example>
    [PrivateData]
    public decimal? CurrentTotalAmount { get; init; }

    /// <summary>Tournament prize money now, with <see cref="CurrentTotalAmount"/>.</summary>
    /// <example>2250.00</example>
    [PrivateData]
    public decimal? CurrentTournamentPrizeMoney { get; init; }

    /// <summary>Series payouts now, with <see cref="CurrentTotalAmount"/>.</summary>
    /// <example>500.00</example>
    [PrivateData]
    public decimal? CurrentSeriesPayouts { get; init; }

    /// <summary>Pay for work now, with <see cref="CurrentTotalAmount"/>.</summary>
    /// <example>2500.00</example>
    [PrivateData]
    public decimal? CurrentPay { get; init; }

    /// <summary>When a mailed copy was last asked for, confirmed or not.</summary>
    /// <example>2027-01-25T14:00:00+00:00</example>
    public DateTimeOffset? MailRequestedAtUtc { get; init; }

    /// <summary>Earnings changed after the return was sent.</summary>
    /// <example>false</example>
    public required bool NeedsCorrection { get; init; }

    /// <summary>Whether the draft can be discarded.</summary>
    /// <example>false</example>
    public required bool CanDiscard { get; init; }

    /// <summary>Whether to offer "Mail a copy".</summary>
    /// <example>true</example>
    public required bool CanOrderMail { get; init; }

    /// <summary>TaxBandits' error code.</summary>
    /// <example>R00-000024</example>
    public string? ErrorCode { get; init; }

    /// <summary>The field TaxBandits named.</summary>
    /// <example>FirstNm</example>
    public string? ErrorField { get; init; }
}