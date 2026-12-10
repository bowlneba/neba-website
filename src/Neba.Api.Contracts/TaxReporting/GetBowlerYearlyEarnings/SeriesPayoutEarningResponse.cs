using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

/// <summary>A Series payout a bowler earned in a tax year.</summary>
public sealed record SeriesPayoutEarningResponse
{
    /// <summary>The Series' identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string SeriesId { get; init; }

    /// <summary>The Series' name.</summary>
    /// <example>Sample Series</example>
    public required string SeriesName { get; init; }

    /// <summary>The date the payout counts in: the Placement end date or the Finale date.</summary>
    /// <example>2026-10-04</example>
    public required DateOnly PayoutDate { get; init; }

    /// <summary>The prize fund position paid.</summary>
    /// <example>1</example>
    public required int Position { get; init; }

    /// <summary>The payout amount.</summary>
    /// <example>750.00</example>
    [PrivateData]
    public required decimal Amount { get; init; }
}
