namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>One place prize.</summary>
public sealed record PlacePrizeResponse
{
    /// <summary>Where they finished.</summary>
    /// <example>1</example>
    public required int Place { get; init; }

    /// <summary>Who placed.</summary>
    /// <example>01JSTX1234567890ABCDEFGH1J</example>
    public required string BowlerId { get; init; }

    /// <summary>The display name.</summary>
    /// <example>Alex Smith</example>
    public required string Name { get; init; }

    /// <summary>Best qualifying total, when there is one.</summary>
    /// <example>1105</example>
    public int? QualifyingTotal { get; init; }

    /// <summary>Points earned.</summary>
    /// <example>100</example>
    public required int Points { get; init; }

    /// <summary>Place money after the other lines come off.</summary>
    /// <example>1500</example>
    public required decimal PlaceMoney { get; init; }

    /// <summary>The money the result holds.</summary>
    /// <example>1575</example>
    public required decimal RecordedMoney { get; init; }

    /// <summary>Title entry cash inside the recorded money.</summary>
    /// <example>300</example>
    public decimal? TitleEntryCash { get; init; }

    /// <summary>Whether they earn an entry to the Tournament of Champions.</summary>
    /// <example>true</example>
    public required bool ChampionsEntry { get; init; }

    /// <summary>Whether the money went to SMART.</summary>
    /// <example>false</example>
    public required bool IsScholarship { get; init; }
}
