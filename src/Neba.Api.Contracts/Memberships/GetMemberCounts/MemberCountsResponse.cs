namespace Neba.Api.Contracts.Memberships.GetMemberCounts;

/// <summary>A membership year's members: the total, by month and by state. Null means no data, never zero.</summary>
public sealed record MemberCountsResponse
{
    /// <summary>The date the total is counted at: today, or 31 December of a past year.</summary>
    /// <example>2026-06-15</example>
    public required DateOnly AsOf { get; init; }

    /// <summary>Members by <see cref="AsOf"/>; null when the year has no memberships of the types shown.</summary>
    /// <example>987</example>
    public int? Total { get; init; }

    /// <summary>Members of the year before on the same date; null when that year has none.</summary>
    /// <example>952</example>
    public int? PriorTotalAtSameDate { get; init; }

    /// <summary>November of the year before through December.</summary>
    public required IReadOnlyCollection<MemberMonthResponse> Months { get; init; }

    /// <summary>Where the members live; empty when there is no total.</summary>
    public required IReadOnlyCollection<MemberStateResponse> States { get; init; }
}
