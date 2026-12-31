namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>What staff save on the prize list page.</summary>
public sealed record PrizeListInput
{
    /// <summary>The side prizes, replacing those saved before.</summary>
    public required IReadOnlyCollection<SidePrizeInput> SidePrizes { get; init; }

    /// <summary>The high side cut prize before it is split; null when nobody has it.</summary>
    /// <example>100</example>
    public decimal? HighSideCutTotal { get; init; }

    /// <summary>Only the place prize ticks staff changed.</summary>
    public required IReadOnlyCollection<PlaceScholarshipInput> PlaceMarks { get; init; }
}
