using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Users;

internal static class UsersModule
{
    public const string Route = "/management/users";

    public const string CreateRoute = Route + "/new";

    /// <summary>The list's status filter for accounts whose invitation was not accepted.</summary>
    public const string InvitedStatus = "invited";

    public const string Policy = "Permission:System.GetUsers";

    public static readonly ManagementModule Module = new()
    {
        Name = "Users",
        Group = ManagementGroups.System,
        Route = Route,
        Icon = "group",
        Permission = Permissions.GetUsers,
    };

    /// <summary>The list's address. The search term is never part of it, because it can be an email address.</summary>
    public static string Href(string? status = null, int page = 1)
    {
        var query = new List<string>(2);

        if (status is not null)
        {
            query.Add("status=" + Uri.EscapeDataString(status));
        }

        if (page > 1)
        {
            query.Add("page=" + page.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
    }

    public static string EditHref(string userId) => Route + "/" + Uri.EscapeDataString(userId) + "/edit";
}