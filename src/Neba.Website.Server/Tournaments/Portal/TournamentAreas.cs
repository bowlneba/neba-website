using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The portal's real areas.
/// </summary>
internal static class TournamentAreas
{
    /// <summary>The value of <c>Permissions.SetLanePattern.PolicyName</c>, which an attribute cannot read.</summary>
    public const string LanePatternPolicy = "Permission:Tournaments.SetLanePattern";

    /// <summary>The value of <c>Permissions.SetSideCuts.PolicyName</c>, which an attribute cannot read.</summary>
    public const string SideCutsPolicy = "Permission:Tournaments.SetSideCuts";

    /// <summary>The value of <c>Permissions.ViewFines.PolicyName</c>, which an attribute cannot read.</summary>
    public const string FinesPolicy = "Permission:Fines.View";

    /// <summary>The value of <c>Permissions.ViewTournamentArtifacts.PolicyName</c>, which an attribute cannot read.</summary>
    public const string ArtifactsPolicy = "Permission:Tournaments.ViewArtifacts";

    public static readonly TournamentArea Artifacts = new()
    {
        Name = "Artifacts",
        Path = "artifacts",
        Icon = "folder",
        Permission = Permissions.ViewTournamentArtifacts
    };

    public static readonly TournamentArea LanePattern = new()
    {
        Name = "Lane Pattern",
        Group = TournamentAreaGroups.Setup,
        Path = "lane-pattern",
        Icon = "water_drop",
        Permission = Permissions.SetLanePattern
    };

    public static readonly TournamentArea SideCuts = new()
    {
        Name = "Side Cuts",
        Group = TournamentAreaGroups.Setup,
        Path = "side-cuts",
        Icon = "groups",
        HiddenForTeams = true,
        Permission = Permissions.SetSideCuts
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

    /// <summary>The value of <c>Permissions.ViewScores.PolicyName</c>, which an attribute cannot read.</summary>
    public const string ScoresPolicy = "Permission:Scores.View";

    public static readonly TournamentArea Scores = new()
    {
        Name = "Scores",
        Group = TournamentAreaGroups.Competition,
        Path = "scores",
        IsPerSquad = true,
        HiddenForTeams = true,
        Icon = "scoreboard",
        Permission = Permissions.ViewScores
    };

    /// <summary>The value of <c>Permissions.PrintFinalsReports.PolicyName</c>, which an attribute cannot read.</summary>
    public const string ReportsPolicy = "Permission:Tournaments.PrintFinalsReports";

    public static readonly TournamentArea Fines = new()
    {
        Name = "Fines",
        Group = TournamentAreaGroups.Money,
        Path = "fines",
        Icon = "receipt_long",
        Permission = Permissions.ViewFines
    };

    /// <summary>The value of <c>Permissions.ManageLineage.PolicyName</c>, which an attribute cannot read.</summary>
    public const string LineagePolicy = "Permission:Tournaments.ManageLineage";

    public static readonly TournamentArea Lineage = new()
    {
        Name = "Lineage",
        Group = TournamentAreaGroups.Money,
        Path = "lineage",
        Icon = "request_quote",
        Permission = Permissions.ManageLineage
    };

    /// <summary>The value of <c>Permissions.ManageSideFunds.PolicyName</c>, which an attribute cannot read.</summary>
    public const string SidePrizeFundsPolicy = "Permission:Tournaments.ManageSideFunds";

    public static readonly TournamentArea SidePrizeFunds = new()
    {
        Name = "Side Prize Funds",
        Group = TournamentAreaGroups.Money,
        Path = "side-prize-funds",
        Icon = "savings",
        HiddenForTeams = true,
        Permission = Permissions.ManageSideFunds
    };

    /// <summary>The value of <c>Permissions.ManagePrizeList.PolicyName</c>, which an attribute cannot read.</summary>
    public const string PrizeListPolicy = "Permission:Tournaments.ManagePrizeList";

    public static readonly TournamentArea PrizeList = new()
    {
        Name = "Prize List",
        Group = TournamentAreaGroups.WrapUp,
        Path = "prize-list",
        Icon = "emoji_events",
        Permission = Permissions.ManagePrizeList
    };

    public static readonly TournamentArea Reports = new()
    {
        Name = "Reports",
        Group = TournamentAreaGroups.WrapUp,
        Path = "reports",
        Icon = "description",
        HiddenForTeams = true,
        Permission = Permissions.PrintFinalsReports
    };
}