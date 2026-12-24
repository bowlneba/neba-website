using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The portal's real areas.
/// </summary>
internal static class TournamentAreas
{
    /// <summary>The value of <c>Permissions.SetLanePattern.PolicyName</c>, which an attribute cannot read.</summary>
    public const string LanePatternPolicy = "Permission:Tournaments.SetLanePattern";

    public static readonly TournamentArea LanePattern = new()
    {
        Name = "Lane Pattern",
        Group = TournamentAreaGroups.Setup,
        Path = "lane-pattern",
        Icon = "water_drop",
        Permission = Permissions.SetLanePattern
    };

    /// <summary>The value of <c>Permissions.ViewRegistrations.PolicyName</c>, which an attribute cannot read.</summary>
    public const string LaneAssignmentsPolicy = "Permission:Registrations.View";

    public static readonly TournamentArea LaneAssignments = new()
    {
        Name = "Lane Assignments",
        Group = TournamentAreaGroups.Competition,
        Path = "lanes",
        IsPerSquad = true,
        Icon = "view_column",
        Permission = Permissions.ViewRegistrations
    };
}
