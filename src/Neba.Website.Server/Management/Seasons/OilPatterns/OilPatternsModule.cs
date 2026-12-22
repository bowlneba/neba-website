using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Seasons.OilPatterns;

internal static class OilPatternsModule
{
    public const string Route = "/management/oil-patterns";
    public const string NewRoute = Route + "/new";
    public const string Policy = "Permission:OilPatterns.View";
    public const string CreatePolicy = "Permission:OilPatterns.Create";

    public static readonly ManagementModule Module = new()
    {
        Name = "Oil Patterns",
        Group = ManagementGroups.Seasons,
        Route = Route,
        Icon = "water_drop",
        Permission = Permissions.ViewOilPatterns,
    };

    public static string RecordHref(string oilPatternId) => Route + "/" + Uri.EscapeDataString(oilPatternId);
}
