namespace Neba.Website.Server.Management.Users;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// Sends the addresses the user pages had before they moved into the Management Portal, so bookmarks keep working.
/// The page each one leads to does the permission check.
/// </summary>
internal static class OldUserAddresses
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapOldUserAddresses()
        {
            endpoints.MapGet("/account/users", (HttpRequest request)
                => Results.Redirect(UsersModule.Route + request.QueryString))
                .AllowAnonymous();
            endpoints.MapGet("/account/create-user", () => Results.Redirect(UsersModule.CreateRoute))
                .AllowAnonymous();
            endpoints.MapGet("/account/users/{userId}/edit", (string userId)
                => Results.Redirect(UsersModule.EditHref(userId)))
                .AllowAnonymous();
        }
    }
}