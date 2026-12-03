using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.BowlingCenters;

internal static class BowlingCentersModule
{
    public const string Route = "/management/bowling-centers";

    public const string Policy = "Permission:BowlingCenters.ViewCenters";

    public static readonly ManagementModule Module = new()
    {
        Name = "Bowling Centers",
        Route = Route,
        Icon = "domain",
        Permission = Permissions.ViewBowlingCenters,
    };

    public static string RecordHref(string certificationNumber) => Route + "/" + Uri.EscapeDataString(certificationNumber);

    public static string? StatusPillClass(string status)
        => status switch
        {
            "Open" => "mgmt-pill-good",
            "Uncertified" => "mgmt-pill-warn",
            _ => null,
        };
}
