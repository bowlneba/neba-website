using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Users;

internal static class UsersModule
{
    public const string Route = "/management/users";

    public const string CreateRoute = Route + "/new";

    public const string Policy = "Permission:System.GetUsers";

    public static readonly ManagementModule Module = new()
    {
        Name = "Users",
        Group = ManagementGroups.System,
        Route = Route,
        Icon = "group",
        Permission = Permissions.GetUsers,
    };

    public static string EditHref(string userId) => Route + "/" + Uri.EscapeDataString(userId) + "/edit";
}
