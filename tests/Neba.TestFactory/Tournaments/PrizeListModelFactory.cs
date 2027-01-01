using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListModelFactory
{
    public static readonly DateOnly ValidDate = new(2026, 10, 17);

    internal static PrizeListModel Create(
        IReadOnlyList<PrizeListPlaceRow>? places = null,
        IReadOnlyList<PrizeListSideRow>? sidePrizes = null,
        int? entries = 94,
        int finalists = 18,
        IReadOnlyList<string>? lanePatterns = null,
        IReadOnlyList<PrizeListFund>? funds = null)
        => new(
            "Sample Open Singles", "Sample Lanes", ValidDate, ValidDate, entries, finalists,
            lanePatterns ?? ["Stone Street, 40 ft"],
            places ?? [PrizeListPlaceRowFactory.Create()],
            sidePrizes ?? [PrizeListSideRowFactory.Create()],
            funds ?? []);
}