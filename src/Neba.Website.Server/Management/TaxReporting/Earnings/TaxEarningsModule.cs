using System.Globalization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;

namespace Neba.Website.Server.Management.TaxReporting.Earnings;

internal static class TaxEarningsModule
{
    public const string Route = "/management/tax/earnings";

    public const string Policy = "Permission:Tax.ViewReadiness";

    public static readonly ManagementModule Module = new()
    {
        Name = "1099 Earnings",
        Group = ManagementGroups.TaxReporting,
        Route = Route,
        Icon = "receipt_long",
        Permission = Permissions.ViewTaxReadiness,
    };

    /// <summary>The <c>filter</c> value that shows the differences from the Software. Not an API filter.</summary>
    public const string DiffersView = "differs";

    /// <summary>The page's address. Leaves out the defaults; a null year means the current one.</summary>
    public static string Href(int? year, string filter = YearlyEarningsFilterValues.All, int page = 1, string? tinStatus = null)
    {
        List<string> query = [];

        if (year is { } value)
        {
            query.Add("year=" + value.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.Equals(filter, YearlyEarningsFilterValues.All, StringComparison.Ordinal))
        {
            query.Add("filter=" + Uri.EscapeDataString(filter));
        }

        if (tinStatus is not null)
        {
            query.Add("tinStatus=" + Uri.EscapeDataString(tinStatus));
        }

        if (page > 1)
        {
            query.Add("page=" + page.ToString(CultureInfo.InvariantCulture));
        }

        return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
    }

    /// <summary>One bowler's tax record. Under <see cref="Route"/>, so this module owns it.</summary>
    public static string TaxRecordHref(string bowlerId) => Route + "/tax-record/" + Uri.EscapeDataString(bowlerId);
}
