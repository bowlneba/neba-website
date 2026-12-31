using Neba.Api.Features.Tournaments.GetPrizeList;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListDtoFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGH1J";
    public const string ValidArtifactId = "01JZ8K3M4N5P6Q7R8S9T0V1W2Y";
    public static readonly DateTimeOffset ValidSavedAtUtc = new(2026, 10, 5, 12, 0, 0, TimeSpan.Zero);

    // Every collection holds one item, so a mapping that drops a field shows.
    internal static PrizeListDto Create(
        bool isOpen = true,
        SavedCopyDto? publicCopy = null,
        SavedCopyDto? usbcCopy = null)
        => new()
        {
            IsOpen = isOpen,
            TournamentType = "Singles",
            TeamSize = 1,
            SavedAtUtc = ValidSavedAtUtc,
            SidePrizes = [new("HighSideCut", null, ValidBowlerId, 50m, true)],
            Suggestions = [new("Ball", "FirstOut", ValidBowlerId, null, false)],
            SideCutCandidates = [new(ValidBowlerId, 1042, "Senior")],
            Bowlers = [new(ValidBowlerId, "Alex Smith", true, 1042, false)],
            UnusedEntryHolders = [new(ValidBowlerId, "Sam Jones", false, null, true)],
            PlacePrizes = [new(1, ValidBowlerId, "Alex Smith", 1042, 100, 500m, 800m, 300m, false, true)],
            PublicCopy = publicCopy ?? new(ValidArtifactId, ValidSavedAtUtc, false),
            UsbcCopy = usbcCopy,
            TitleEligible = true,
            HighSideCutTotal = 50m,
            DefaultTitleEntryCash = 300m,
            UnusedEntryAmount = 150m,
            TitleWinners = [new(ValidBowlerId, "Spring Open", new DateOnly(2026, 3, 1))]
        };
}
