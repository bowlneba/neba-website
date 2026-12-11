namespace Neba.Api.Contracts.Memberships.GetMemberCounts;

/// <summary>Members who live in one state.</summary>
public sealed record MemberStateResponse
{
    /// <summary>A New England state code, "Other" or "Unknown".</summary>
    /// <example>CT</example>
    public required string State { get; init; }

    /// <summary>The members there.</summary>
    /// <example>312</example>
    public required int Count { get; init; }
}
