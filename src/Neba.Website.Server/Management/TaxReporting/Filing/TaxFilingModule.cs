using System.Globalization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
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

    /// <summary>The page's address. Leaves out the defaults; a null year means the page's own default, and the form defaults to 1099-MISC.</summary>
    public static string Href(int? year, string? form = null)
    {
        List<string> query = [];

        if (year is { } value)
        {
            query.Add("year=" + value.ToString(CultureInfo.InvariantCulture));
        }

        if (form is not null && !string.Equals(form, TaxFormValues.Misc1099, StringComparison.Ordinal))
        {
            query.Add("form=" + Uri.EscapeDataString(form));
        }

        return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
    }

    /// <summary>A bowler's tax record, with a way back here to the same year and form.</summary>
    public static string TaxRecordHref(string bowlerId, int year, string form)
    {
        var href = TaxEarningsModule.TaxRecordHref(bowlerId) + "?from=" + Origin + "&year=" + year.ToString(CultureInfo.InvariantCulture);

        return string.Equals(form, TaxFormValues.Misc1099, StringComparison.Ordinal)
            ? href
            : href + "&form=" + Uri.EscapeDataString(form);
    }
}