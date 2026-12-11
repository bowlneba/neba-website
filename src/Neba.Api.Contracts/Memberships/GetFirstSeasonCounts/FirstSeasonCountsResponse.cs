namespace Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;

/// <summary>A membership year's new members.</summary>
public sealed record FirstSeasonCountsResponse
{
    /// <summary>Bowlers who hold a New Member membership for the year.</summary>
    /// <example>84</example>
    public required int NewMembers { get; init; }

    /// <summary>How many of them bowled 2 or more tournaments; null when the year has no statistics.</summary>
    /// <example>51</example>
    public int? BowledTwoOrMore { get; init; }
}
