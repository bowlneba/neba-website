using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundBowlerResponseFactory
{
    public static SidePrizeFundBowlerResponse Create(
        string? bowlerId = null, string? name = null, int? resultPlace = null,
        bool mayTakeScholarship = true, bool startsAsScholarship = true)
        => new()
        {
            BowlerId = bowlerId ?? SidePrizeFundIds.ValidBowlerId,
            Name = name ?? "Dana Ruiz",
            ResultPlace = resultPlace ?? 12,
            MayTakeScholarship = mayTakeScholarship,
            StartsAsScholarship = startsAsScholarship
        };
}
