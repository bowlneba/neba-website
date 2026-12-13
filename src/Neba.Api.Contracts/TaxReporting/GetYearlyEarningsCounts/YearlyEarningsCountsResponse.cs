namespace Neba.Api.Contracts.TaxReporting.GetYearlyEarningsCounts;

/// <summary>A tax year's earner counts. Numbers only, for the portal Home.</summary>
public sealed record YearlyEarningsCountsResponse
{
    /// <summary>The calendar year, in Eastern time.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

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

    /// <summary>How many bowlers "check all" would send.</summary>
    /// <example>12</example>
    public int TinCheckableCount { get; init; }
}
