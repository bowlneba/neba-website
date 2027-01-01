using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundPlaceResponseFactory
{
    public static SidePrizeFundPlaceResponse Create(int? place = null, decimal? amount = null)
        => new()
        {
            Place = place ?? 1,
            Amount = amount ?? 600m
        };
}
