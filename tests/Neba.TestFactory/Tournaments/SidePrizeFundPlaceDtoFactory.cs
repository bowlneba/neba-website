using Neba.Api.Features.Tournaments.ListSidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundPlaceDtoFactory
{
    internal static SidePrizeFundPlaceDto Create(int? place = null, decimal? amount = null)
        => new(place ?? 1, amount ?? 600m);
}
