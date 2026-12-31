namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>Values sent on commands. The names match SidePrizeKind.</summary>
public static class SidePrizeKindValues
{
    /// <summary>High qualifier.</summary>
    public const int HighQualifier = 1;

    /// <summary>High side cut.</summary>
    public const int HighSideCut = 2;

    /// <summary>Bowling ball.</summary>
    public const int Ball = 3;

    /// <summary>Cash in place of a Champions entry.</summary>
    public const int TitleEntryCash = 4;

    /// <summary>Unused Champions entry.</summary>
    public const int UnusedEntry = 5;
}
