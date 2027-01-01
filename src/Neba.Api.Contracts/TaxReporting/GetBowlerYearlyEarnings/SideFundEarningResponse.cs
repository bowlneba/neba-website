namespace Neba.Api.Contracts.TaxReporting.GetBowlerYearlyEarnings;

/// <summary>A side prize fund win.</summary>
public sealed record SideFundEarningResponse
{
    /// <summary>The tournament's identifier.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string TournamentId { get; init; }

    /// <summary>The tournament's name.</summary>
    /// <example>Sample Open</example>
    public required string TournamentName { get; init; }

    /// <summary>When the tournament ended.</summary>
    /// <example>2026-06-07</example>
    public required DateOnly EndDate { get; init; }

    /// <summary>The fund's name.</summary>
    /// <example>Youth Prize Fund</example>
    public required string FundName { get; init; }

    /// <summary>The money.</summary>
    /// <example>100</example>
    public required decimal Amount { get; init; }

    /// <summary>Whether it went to scholarship, so it is not 1099 earnings.</summary>
    /// <example>false</example>
    public required bool IsScholarship { get; init; }
}
