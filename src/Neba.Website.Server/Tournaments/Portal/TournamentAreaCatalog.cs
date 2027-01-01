using System.Security.Claims;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The registered areas. The sidebar, the portal policy and the lock on every portal page all read them.
/// </summary>
internal sealed class TournamentAreaCatalog(IReadOnlyCollection<TournamentArea> areas)
{
    // Every area goes here, in sidebar order. A portal address that no area owns is refused.
    private static readonly IReadOnlyCollection<TournamentArea> Registered =
        [
            TournamentAreas.Artifacts,
            TournamentAreas.LanePattern, TournamentAreas.SideCuts, TournamentAreas.LaneAssignments, TournamentAreas.Scores,
            TournamentAreas.Fines, TournamentAreas.Lineage, TournamentAreas.SidePrizeFunds, TournamentAreas.PrizeList, TournamentAreas.Reports
        ];

    public static TournamentAreaCatalog Create() => new(Registered);

    public IReadOnlyCollection<TournamentArea> VisibleTo(ClaimsPrincipal user, bool isTeamEvent = false)
        => [.. areas.Where(area => user.HasAnyPermission([area.Permission]) && !(isTeamEvent && area.HiddenForTeams))];

    /// <summary>
    /// True when <paramref name="user"/> may open the portal: at least one area, or one of the overview's own actions.
    /// </summary>
    public bool CanOpenOverview(ClaimsPrincipal user)
        => user.HasAnyPermission(TournamentPortal.OverviewPermissions)
            || areas.Any(area => user.HasAnyPermission([area.Permission]));

    /// <summary>The area that owns <paramref name="areaPath"/>, or null. The longest match wins.</summary>
    public TournamentArea? FindOwner(string areaPath)
        => areas.Where(area => area.Owns(areaPath)).MaxBy(area => area.Path.Length);
}