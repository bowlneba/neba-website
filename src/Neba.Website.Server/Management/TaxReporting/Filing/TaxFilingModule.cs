using System.Globalization;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Server.Management.TaxReporting.Filing;

internal static class TaxFilingModule
{
    public const string Route = "/management/tax/filing";

    public const string Policy = "Permission:Tax.ViewReadiness";

    /// <summary>The tax record's <c>from</c> value when it was opened from Filing.</summary>
    public const string Origin = "filing";

    public static readonly ManagementModule Module = new()
    {
        Name = "1099 Filing",
        Group = ManagementGroups.TaxReporting,
        Route = Route,
        Icon = "send",
        Permission = Permissions.ViewTaxReadiness,
    };

    /// <summary>The page's address. A null year means the page's own default.</summary>
    public static string Href(int? year)
        => year is { } value ? Route + "?year=" + value.ToString(CultureInfo.InvariantCulture) : Route;

    /// <summary>A bowler's tax record, with a way back here.</summary>
    public static string TaxRecordHref(string bowlerId, int year)
        => TaxEarningsModule.TaxRecordHref(bowlerId) + "?from=" + Origin + "&year=" + year.ToString(CultureInfo.InvariantCulture);
}
