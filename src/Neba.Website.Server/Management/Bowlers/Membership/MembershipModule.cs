using System.Globalization;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Bowlers.Membership;

internal static class MembershipModule
{
    public const string Route = "/management/membership";

    public const string NotRenewedRoute = Route + "/not-renewed";

    public const string Policy = "Permission:Memberships.View";

    public static readonly ManagementModule Module = new()
    {
        Name = "Membership",
        Group = ManagementGroups.Bowlers,
        Route = Route,
        Icon = "badge",
        Permission = Permissions.ViewMemberships,
    };

    /// <summary>The dashboard's address. A null year means the current one; no excluded types means all.</summary>
    public static string Href(int? year, IReadOnlyCollection<string>? excludedTypes = null)
    {
        List<string> query = [];

        if (year is { } value)
        {
            query.Add("year=" + value.ToString(CultureInfo.InvariantCulture));
        }

        query.AddRange((excludedTypes ?? []).Select(type => "excludeType=" + Uri.EscapeDataString(type)));

        return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
    }

    /// <summary>The not renewed list's address. Leaves out page 1.</summary>
    public static string NotRenewedHref(int year, int page = 1)
    {
        var href = NotRenewedRoute + "?year=" + year.ToString(CultureInfo.InvariantCulture);

        return page > 1 ? href + "&page=" + page.ToString(CultureInfo.InvariantCulture) : href;
    }
}
