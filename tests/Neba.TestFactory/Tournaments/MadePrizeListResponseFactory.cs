using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class MadePrizeListResponseFactory
{
    public static MadePrizeListResponse Create()
        => new()
        {
            Public = SavedPrizeListCopyResponseFactory.Create(),
            Usbc = SavedPrizeListCopyResponseFactory.Create()
        };
}
