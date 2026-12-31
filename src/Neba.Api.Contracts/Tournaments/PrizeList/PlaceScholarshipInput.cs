namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A changed scholarship tick on a place prize.</summary>
public sealed record PlaceScholarshipInput
{
    /// <summary>Who placed.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>Whether the money went to SMART.</summary>
    /// <example>true</example>
    public required bool IsScholarship { get; init; }
}
