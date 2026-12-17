using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

/// <summary>A tournament prize a bowler earned in a tax year.</summary>
public sealed record TournamentEarningResponse
{
    /// <summary>The tournament's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGHIJ</example>
    public required string TournamentId { get; init; }

    /// <summary>The tournament's name.</summary>
    /// <example>Sample Open</example>
    public required string TournamentName { get; init; }

    /// <summary>The date the tournament ended.</summary>
    /// <example>2026-06-07</example>
    public required DateOnly EndDate { get; init; }

    /// <summary>The bowler's place in the tournament.</summary>
    /// <example>1</example>
    public required int Place { get; init; }

    /// <summary>The prize money.</summary>
    /// <example>1200.00</example>
    [PrivateData]
    public required decimal Amount { get; init; }

    /// <summary>Whether the prize went to scholarship (SMART), which keeps it out of the year's totals.</summary>
    /// <example>false</example>
    public required bool IsScholarship { get; init; }
}