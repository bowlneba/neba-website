using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal.Samples;

/// <summary>
/// Areas that show how the sidebar is grouped until real ones arrive. The first real area removes this whole folder.
/// </summary>
internal static class SampleAreas
{
    /// <summary>The value of <c>Permissions.ManageTournamentStatus.PolicyName</c>, which an attribute cannot read.</summary>
    public const string Policy = "Permission:Tournaments.ManageTournamentStatus";

    public static readonly TournamentArea LanePattern = Create("Lane Pattern", TournamentAreaGroups.Setup, "lane-pattern", "water_drop");

    public static readonly TournamentArea LaneAssignments =
        Create("Lane Assignments", TournamentAreaGroups.Competition, "lanes", "view_column") with { IsPerSquad = true };

    public static readonly TournamentArea Finals = Create("Finals", TournamentAreaGroups.Competition, "finals", "emoji_events");

    public static readonly TournamentArea Fines = Create("Fines", TournamentAreaGroups.Money, "fines", "receipt_long");

    public static readonly TournamentArea Reports = Create("Reports", TournamentAreaGroups.WrapUp, "reports", "description");

    public static IReadOnlyCollection<TournamentArea> All { get; } = [LanePattern, LaneAssignments, Finals, Fines, Reports];

    private static TournamentArea Create(string name, string group, string path, string icon)
        => new() { Name = name, Group = group, Path = path, Icon = icon, Permission = Permissions.ManageTournamentStatus, IsPlaceholder = true };
}