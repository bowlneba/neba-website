namespace Neba.Api.Contracts.Memberships.GetMemberCounts;

/// <summary>Members by the end of one month.</summary>
public sealed record MemberMonthResponse
{
    /// <summary>The last day of the chosen year's month.</summary>
    /// <example>2026-01-31</example>
    public required DateOnly MonthEnd { get; init; }

    /// <summary>Members of the chosen year; null for a month not started or a year with none.</summary>
    /// <example>640</example>
    public int? Count { get; init; }

    /// <summary>Members of the year before, one year earlier; null in the same cases.</summary>
    /// <example>612</example>
    public int? PriorCount { get; init; }
}
