using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.TaxReporting.GetTaxYear;

/// <summary>A tax year's threshold, earner counts and total earnings.</summary>
public sealed record TaxYearDetailResponse
{
    /// <summary>The calendar year, in Eastern time.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>The 1099 reporting threshold for the year; null when none is set.</summary>
    /// <example>2000.00</example>
    public decimal? ThresholdAmount { get; init; }

    /// <summary>Whether the year is the current Eastern year.</summary>
    /// <example>true</example>
    public required bool IsCurrent { get; init; }

    /// <summary>How many bowlers earned money in the year, left-out bowlers included.</summary>
    /// <example>214</example>
    public required int EarnerCount { get; init; }

    /// <summary>How many bowlers are at or over the threshold and not left out.</summary>
    /// <example>18</example>
    public required int AtOrOverCount { get; init; }

    /// <summary>How many of those at or over the threshold have no SSN on file.</summary>
    /// <example>3</example>
    public required int AtOrOverWithoutSsnCount { get; init; }

    /// <summary>How many bowlers are left out: deceased, or an address outside the US.</summary>
    /// <example>2</example>
    public required int LeftOutCount { get; init; }

    /// <summary>The total paid in the year, left-out bowlers included.</summary>
    /// <example>98450.00</example>
    [PrivateData]
    public required decimal TotalEarnings { get; init; }
}
