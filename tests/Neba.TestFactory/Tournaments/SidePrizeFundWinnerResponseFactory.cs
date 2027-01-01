using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundWinnerResponseFactory
{
    public static SidePrizeFundWinnerResponse Create(
        string? bowlerId = null, string? name = null, int? place = null, decimal? amount = null,
        bool isScholarship = false, bool isEligible = true)
        => new()
        {
            BowlerId = bowlerId ?? SidePrizeFundIds.ValidBowlerId,
            Name = name ?? "Dana Ruiz",
            Place = place ?? 1,
            Amount = amount ?? 600m,
            IsScholarship = isScholarship,
            IsEligible = isEligible
        };
}
