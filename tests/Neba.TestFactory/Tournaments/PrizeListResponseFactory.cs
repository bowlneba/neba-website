using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListResponseFactory
{
    public static readonly DateTimeOffset ValidSavedAtUtc = new(2027, 7, 11, 22, 0, 0, TimeSpan.Zero);

    // A never-saved singles list with one bowler in every section that needs one.
    public static PrizeListResponse Create(
        bool isOpen = true,
        int teamSize = 1,
        bool titleEligible = false,
        DateTimeOffset? savedAtUtc = null,
        decimal? highSideCutTotal = null,
        IReadOnlyCollection<SidePrizeResponse>? sidePrizes = null,
        IReadOnlyCollection<SidePrizeResponse>? suggestions = null,
        IReadOnlyCollection<SideCutCandidateResponse>? candidates = null,
        IReadOnlyCollection<PrizeBowlerResponse>? bowlers = null,
        IReadOnlyCollection<PrizeBowlerResponse>? unusedEntryHolders = null,
        IReadOnlyCollection<PlacePrizeResponse>? placePrizes = null,
        IReadOnlyCollection<TitleWinnerResponse>? titleWinners = null,
        SavedPrizeListCopyResponse? publicCopy = null,
        SavedPrizeListCopyResponse? usbcCopy = null)
        => new()
        {
            IsOpen = isOpen,
            TournamentType = teamSize == 1 ? "Singles" : "Doubles",
            TeamSize = teamSize,
            TitleEligible = titleEligible,
            SavedAtUtc = savedAtUtc,
            HighSideCutTotal = highSideCutTotal,
            DefaultTitleEntryCash = 300m,
            UnusedEntryAmount = 150m,
            SidePrizes = sidePrizes ?? [],
            Suggestions = suggestions ?? [],
            SideCutCandidates = candidates ?? [],
            Bowlers = bowlers ?? [PrizeBowlerResponseFactory.Create()],
            UnusedEntryHolders = unusedEntryHolders ?? [],
            PlacePrizes = placePrizes ?? [PlacePrizeResponseFactory.Create()],
            TitleWinners = titleWinners ?? [],
            PublicCopy = publicCopy,
            UsbcCopy = usbcCopy
        };
}
