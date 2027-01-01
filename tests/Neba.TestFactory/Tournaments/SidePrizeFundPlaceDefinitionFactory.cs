using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundPlaceDefinitionFactory
{
    internal static SidePrizeFundPlaceDefinition Create(int? place = null, decimal? amount = null)
        => new(place ?? 1, amount ?? 100m);

    /// <summary>Places 1 to the count, paying the amounts given in order.</summary>
    internal static IReadOnlyList<SidePrizeFundPlaceDefinition> Paying(params decimal[] amounts)
        => [.. amounts.Select((amount, index) => Create(index + 1, amount))];
}
