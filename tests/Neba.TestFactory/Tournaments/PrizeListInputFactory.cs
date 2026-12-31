using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListInputFactory
{
    public static PrizeListInput Create(
        IReadOnlyCollection<SidePrizeInput>? sidePrizes = null,
        decimal? highSideCutTotal = null,
        IReadOnlyCollection<PlaceScholarshipInput>? placeMarks = null)
        => new()
        {
            SidePrizes = sidePrizes ?? [SidePrizeInputFactory.Create()],
            HighSideCutTotal = highSideCutTotal,
            PlaceMarks = placeMarks ?? []
        };
}
