namespace Neba.Api.Contracts.Tournaments.PrizeList;

/// <summary>A tournament's prize list as the portal page needs it.</summary>
public sealed record PrizeListResponse
{
    /// <summary>Whether prizes can be entered.</summary>
    /// <example>true</example>
    public required bool IsOpen { get; init; }

    /// <summary>The format's name.</summary>
    /// <example>Singles</example>
    public required string TournamentType { get; init; }

    /// <summary>Bowlers per entry.</summary>
    /// <example>1</example>
    public required int TeamSize { get; init; }

    /// <summary>Whether first place earns a title.</summary>
    /// <example>true</example>
    public required bool TitleEligible { get; init; }

    /// <summary>When the list was last saved; null when never.</summary>
    /// <example>2026-11-15T18:30:00+00:00</example>
    public DateTimeOffset? SavedAtUtc { get; init; }

    /// <summary>The saved high side cut total.</summary>
    /// <example>100</example>
    public decimal? HighSideCutTotal { get; init; }

    /// <summary>The starting amount for title entry cash.</summary>
    /// <example>300</example>
    public decimal? DefaultTitleEntryCash { get; init; }

    /// <summary>The starting amount for an unused entry; null unless this is a Tournament of Champions.</summary>
    /// <example>300</example>
    public decimal? UnusedEntryAmount { get; init; }

    /// <summary>The saved side prizes.</summary>
    public required IReadOnlyCollection<SidePrizeResponse> SidePrizes { get; init; }

    /// <summary>What the scores suggest.</summary>
    public required IReadOnlyCollection<SidePrizeResponse> Suggestions { get; init; }

    /// <summary>Side cut bowlers out of the money.</summary>
    public required IReadOnlyCollection<SideCutCandidateResponse> SideCutCandidates { get; init; }

    /// <summary>The tournament's bowlers, by name.</summary>
    public required IReadOnlyCollection<PrizeBowlerResponse> Bowlers { get; init; }

    /// <summary>Holders of an entry who did not bowl this Tournament of Champions.</summary>
    public required IReadOnlyCollection<PrizeBowlerResponse> UnusedEntryHolders { get; init; }

    /// <summary>Place prizes, by place.</summary>
    public required IReadOnlyCollection<PlacePrizeResponse> PlacePrizes { get; init; }

    /// <summary>First place winners of a title-earning tournament.</summary>
    public required IReadOnlyCollection<TitleWinnerResponse> TitleWinners { get; init; }

    /// <summary>The saved public list.</summary>
    public SavedPrizeListCopyResponse? PublicCopy { get; init; }

    /// <summary>The saved USBC copy.</summary>
    public SavedPrizeListCopyResponse? UsbcCopy { get; init; }
}
