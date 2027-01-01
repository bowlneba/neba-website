using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundPlaceInputFactory
{
    public static SidePrizeFundPlaceInput Create(int? place = null, decimal? amount = null)
        => new()
        {
            Place = place ?? 1,
            Amount = amount ?? 600m
        };
}
