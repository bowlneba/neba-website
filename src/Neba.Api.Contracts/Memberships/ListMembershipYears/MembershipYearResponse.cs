namespace Neba.Api.Contracts.Memberships.ListMembershipYears;

/// <summary>One membership year staff can pick.</summary>
public sealed record MembershipYearResponse
{
    /// <summary>The calendar year yearly memberships end in.</summary>
    /// <example>2026</example>
    public required int Year { get; init; }

    /// <summary>Whether the year is the current Eastern year.</summary>
    /// <example>true</example>
    public required bool IsCurrent { get; init; }

    /// <summary>Whether the year's season has statistics.</summary>
    /// <example>true</example>
    public required bool HasSeasonStatistics { get; init; }
}
