using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundPlaceFactory
{
    internal static SidePrizeFundPlace Create(int? place = null, decimal? amount = null)
        => SidePrizeFundPlace.Create(SidePrizeFundPlaceDefinitionFactory.Create(place, amount)).Value;
}