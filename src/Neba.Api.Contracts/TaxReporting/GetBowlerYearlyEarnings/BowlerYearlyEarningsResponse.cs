namespace Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

/// <summary>Where one bowler's earnings for a tax year came from.</summary>
public sealed record BowlerYearlyEarningsResponse
{
    /// <summary>The bowler's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string BowlerId { get; init; }

    /// <summary>The bowler's name, last name first.</summary>
    /// <example>Pell, Marcus</example>
    public required string BowlerName { get; init; }

    /// <summary>The calendar year, in Eastern time.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>Tournament prizes that ended in the year, by end date.</summary>
    public required IReadOnlyCollection<TournamentEarningResponse> TournamentEarnings { get; init; }

    /// <summary>Series payouts dated in the year, by payout date.</summary>
    public required IReadOnlyCollection<SeriesPayoutEarningResponse> SeriesPayoutEarnings { get; init; }
}
