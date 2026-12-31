using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class TitleWinnerResponseFactory
{
    public static TitleWinnerResponse Create(
        string? bowlerId = null, string? earlierTitleName = null, DateOnly? earlierTitleEndDate = null)
        => new()
        {
            BowlerId = bowlerId ?? PrizeBowlerResponseFactory.ValidBowlerId,
            EarlierTitleName = earlierTitleName,
            EarlierTitleEndDate = earlierTitleEndDate
        };
}
