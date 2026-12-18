using System.Globalization;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.TaxReporting.Pay;

internal static class TaxPayModule
{
    public const string Route = "/management/tax/pay";

    public const string Policy = "Permission:Tax.ViewReadiness";

    public static readonly ManagementModule Module = new()
    {
        Name = "Pay",
        Group = ManagementGroups.TaxReporting,
        Route = Route,
        Icon = "payments",
        Permission = Permissions.ViewTaxReadiness,
    };

    /// <summary>The page's address; a null year means the default one.</summary>
    public static string Href(int? year)
        => year is { } value ? Route + "?year=" + value.ToString(CultureInfo.InvariantCulture) : Route;
}
