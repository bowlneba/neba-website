using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The names the Tournament Portal's parts share, and how its addresses are read.
/// </summary>
internal static class TournamentPortal
{
    public const string HomeRoute = "/tournaments/{Id}/portal";

    /// <summary>Outside every tournament's address, because it stands in for pages of any of them.</summary>
    public const string NoAccessRoute = "/tournament-portal/no-access";

    /// <summary>
    /// Passes for a signed-in person who may open at least one area, or holds one of <see cref="OverviewPermissions"/>.
    /// Guards the overview and the link on the tournament's page alone, and only on the website: an API endpoint guarded by
    /// it would let one area's holder into every other.
    /// </summary>
    public const string AccessPolicy = "CanAccessTournamentPortal";

    /// <summary>Passes for nobody. Guards every portal address that no area owns.</summary>
    public const string RefuseAllPolicy = "TournamentPortalRefuseAll";

    /// <summary>The permissions for the overview's own actions, which open the portal with no area.</summary>
    public static IReadOnlyCollection<Permissions> OverviewPermissions { get; } =
        [Permissions.ManageTournamentStatus, Permissions.DeleteTournament];

    public const string SquadsSegment = "squads";

    private const string TournamentsSegment = "tournaments";
    private const string PortalSegment = "portal";

    public static bool Contains(PathString path)
        => path.StartsWithSegments(NoAccessRoute, StringComparison.OrdinalIgnoreCase) || TryRead(path, out _, out _);

    public static string HomeHref(string tournamentId) => $"{TournamentHref(tournamentId)}/{PortalSegment}";

    public static string TournamentHref(string tournamentId)
        => $"/{TournamentsSegment}/{Uri.EscapeDataString(tournamentId)}";

    /// <summary>
    /// Splits a portal address, or a page's route, into the tournament and what follows <c>/portal/</c>, which is empty
    /// for the overview.
    /// </summary>
    public static bool TryRead(PathString path, out string tournamentId, out string areaPath)
    {
        tournamentId = areaPath = string.Empty;

        if (path.Value?.Split('/') is not ["", var first, { Length: > 0 } id, var third, .. var rest]
            || !first.Equals(TournamentsSegment, StringComparison.OrdinalIgnoreCase)
            || !third.Equals(PortalSegment, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        tournamentId = id;
        areaPath = string.Join('/', rest).TrimEnd('/');

        return true;
    }

    /// <summary>The squad in an area path, or null when the page is not about one squad.</summary>
    public static string? SquadIn(string areaPath)
        => areaPath.Split('/') is [var first, { Length: > 0 } squadId, _, ..]
            && first.Equals(SquadsSegment, StringComparison.OrdinalIgnoreCase)
                ? squadId
                : null;
}