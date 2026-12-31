using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class PlacePrizeResponseFactory
{
    public static PlacePrizeResponse Create(
        int place = 1,
        string? bowlerId = null,
        string name = "Alex Kim",
        decimal recordedMoney = 1000m,
        bool isScholarship = false)
        => new()
        {
            Place = place,
            BowlerId = bowlerId ?? PrizeBowlerResponseFactory.ValidBowlerId,
            Name = name,
            QualifyingTotal = 1121,
            Points = 100,
            PlaceMoney = recordedMoney,
            RecordedMoney = recordedMoney,
            TitleEntryCash = null,
            ChampionsEntry = false,
            IsScholarship = isScholarship
        };
}
