using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class PrizeBowlerResponseFactory
{
    public const string ValidBowlerId = "01JSTX1234567890ABCDEFGH1J";

    public static PrizeBowlerResponse Create(
        string? bowlerId = null,
        string name = "Alex Kim",
        bool mayTakeScholarship = false,
        int? qualifyingTotal = 1121,
        bool isRemoved = false)
        => new()
        {
            BowlerId = bowlerId ?? ValidBowlerId,
            Name = name,
            MayTakeScholarship = mayTakeScholarship,
            QualifyingTotal = qualifyingTotal,
            IsRemoved = isRemoved
        };
}
