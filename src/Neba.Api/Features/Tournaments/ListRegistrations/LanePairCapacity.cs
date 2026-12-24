namespace Neba.Api.Features.Tournaments.ListRegistrations;

/// <summary>
/// The most bowlers a pair of lanes holds, by the management software's rule. The software stores no number, so this
/// copies how it works one out. Remove it when a squad stores its own.
/// </summary>
internal static class LanePairCapacity
{
    private const int LargeCenterLanes = 32;

    /// <summary>Works out the most bowlers on a pair.</summary>
    /// <param name="teamSize">The tournament type's team size.</param>
    /// <param name="lanesInCenter">The center's lane count, or null when it is not known.</param>
    /// <returns>The most bowlers, or null when it depends on a lane count that is not known.</returns>
    public static int? For(int teamSize, int? lanesInCenter)
        => (teamSize, lanesInCenter) switch
        {
            (5, _) => 10,
            (3, _) => 6,
            (_, null) => null,
            (2, >= LargeCenterLanes) => 4,
            (_, >= LargeCenterLanes) => 5,
            _ => 6
        };
}
