using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundWinnerInputFactory
{
    public static SidePrizeFundWinnerInput Create(string? bowlerId = null, int? place = null, decimal? amount = null, bool isScholarship = false)
        => new()
        {
            BowlerId = bowlerId ?? SidePrizeFundIds.ValidBowlerId,
            Place = place ?? 1,
            Amount = amount ?? 600m,
            IsScholarship = isScholarship
        };
}
