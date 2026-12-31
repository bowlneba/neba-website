using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class PlaceScholarshipInputFactory
{
    public static PlaceScholarshipInput Create(string? bowlerId = null, bool isScholarship = true)
        => new()
        {
            BowlerId = bowlerId ?? SidePrizeInputFactory.ValidBowlerId,
            IsScholarship = isScholarship
        };
}
