using Neba.Api.Contracts.Tournaments.PrizeList;

namespace Neba.TestFactory.Tournaments;

public static class SideCutCandidateResponseFactory
{
    public static SideCutCandidateResponse Create(string? bowlerId = null, int total = 1042, string sideCutName = "Senior")
        => new() { BowlerId = bowlerId ?? PrizeBowlerResponseFactory.ValidBowlerId, Total = total, SideCutName = sideCutName };
}
