using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.TaxReporting.GetFilingReview;

/// <summary>A bowler with no live return.</summary>
public sealed record FilingCandidateResponse
{
    /// <summary>The bowler.</summary>
    /// <example>01000000000000000000000001</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name.</summary>
    /// <example>Smith, Pat</example>
    public required string BowlerName { get; init; }

    /// <summary>Tournament prize money.</summary>
    /// <example>2100.00</example>
    [PrivateData]
    public required decimal TournamentPrizeMoney { get; init; }

    /// <summary>Series payouts.</summary>
    /// <example>400.00</example>
    [PrivateData]
    public required decimal SeriesPayouts { get; init; }

    /// <summary>Pay for work. Zero on a 1099-MISC.</summary>
    /// <example>0.00</example>
    [PrivateData]
    public required decimal Pay { get; init; }

    /// <summary>The amount to report.</summary>
    /// <example>2500.00</example>
    [PrivateData]
    public required decimal TotalAmount { get; init; }

    /// <summary>Where the name and SSN check stands.</summary>
    /// <example>verified</example>
    [PrivateData]
    public required string TinStatus { get; init; }

    /// <summary>Whether mail can be trusted to reach them.</summary>
    /// <example>verified</example>
    public required string MailingCheck { get; init; }

    /// <summary>How they would get their copy.</summary>
    /// <example>onlineAccess</example>
    public required string Delivery { get; init; }

    /// <summary>Whether Prepare needs a reason for this bowler.</summary>
    /// <example>false</example>
    public required bool NeedsReason { get; init; }

    /// <summary>Whether to ask staff to verify first.</summary>
    /// <example>false</example>
    public required bool VerifyFirst { get; init; }

    /// <summary>Why they cannot be prepared. Empty when they can.</summary>
    /// <example>[]</example>
    public required IReadOnlyCollection<string> BlockReasons { get; init; }
}