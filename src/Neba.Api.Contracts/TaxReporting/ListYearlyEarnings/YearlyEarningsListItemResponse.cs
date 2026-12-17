using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.OpenApi;

namespace Neba.Api.Contracts.TaxReporting.ListYearlyEarnings;

/// <summary>One bowler on the yearly earnings list.</summary>
public sealed record YearlyEarningsListItemResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public required string BowlerName { get; init; }

    /// <summary>The year's total: tournament prize money plus Series payouts.</summary>
    /// <example>2250.00</example>
    [PrivateData]
    public required decimal Total { get; init; }

    /// <summary>Prize money from tournaments that ended in the year.</summary>
    /// <example>1500.00</example>
    [PrivateData]
    public required decimal TournamentPrizeMoney { get; init; }

    /// <summary>Series payouts dated in the year.</summary>
    /// <example>750.00</example>
    [PrivateData]
    public required decimal SeriesPayouts { get; init; }

    /// <summary>Whether the total is at or over the year's threshold. False when the year has no threshold.</summary>
    /// <example>true</example>
    public required bool IsAtOrOverThreshold { get; init; }

    /// <summary>Whether an SSN is on file for the bowler. Never the SSN itself.</summary>
    /// <example>true</example>
    [PrivateData]
    public required bool HasSsnOnFile { get; init; }

    /// <summary>Why the bowler is left out of 1099 reporting; empty when they are not.</summary>
    /// <example>["deceased"]</example>
    [PrivateData]
    [OpenApiSmartEnum("LeftOutReason")]
    public required IReadOnlyCollection<string> LeftOutReasons { get; init; }

    /// <summary>The TIN status. Null from an API that does not send it yet.</summary>
    /// <example>unverified</example>
    [PrivateData]
    public string? TinStatus { get; init; }

    /// <summary>Whether the Software differs from what the website holds.</summary>
    /// <example>false</example>
    public bool DiffersFromSoftware { get; init; }

    /// <summary>Whether the bowler is 18 or under on December 31 of the year.</summary>
    /// <example>false</example>
    public bool IsEighteenOrUnder { get; init; }
}