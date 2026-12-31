namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A first place winner of a title-earning tournament.</summary>
public sealed record TitleWinnerResponse
{
    /// <summary>The winner.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>The earlier title that holds their entry; null when none.</summary>
    /// <example>Fall Classic</example>
    public string? EarlierTitleName { get; init; }

    /// <summary>When that title's tournament ended.</summary>
    /// <example>2026-05-10</example>
    public DateOnly? EarlierTitleEndDate { get; init; }
}
