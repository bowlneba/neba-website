using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

internal static class BowlerAddressesModule
{
    public const string Route = "/management/bowlers/addresses";

    public const string Policy = "Permission:Bowlers.ViewAddresses";

    public static readonly ManagementModule Module = new()
    {
        Name = "Addresses",
        Group = ManagementGroups.Bowlers,
        Route = Route,
        Icon = "home_pin",
        Permission = Permissions.ViewBowlerAddresses,
    };

    /// <summary>The page's address. The search term is never part of it.</summary>
    public static string Href(string filter = BowlerAddressFilterValues.Unverified, int page = 1, string? bowlerId = null)
    {
        var href = Route + "?filter=" + Uri.EscapeDataString(filter);

        if (page > 1)
        {
            href += "&page=" + page.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return bowlerId is null ? href : href + "&bowler=" + Uri.EscapeDataString(bowlerId);
    }
}
