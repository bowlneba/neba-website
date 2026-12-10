namespace Neba.Api.Contracts.TaxReporting.ListTaxYears;

/// <summary>One tax year on the 1099 page.</summary>
public sealed record TaxYearResponse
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
}
