namespace Neba.Website.Server.Management;

/// <summary>
/// The names the portal's parts share.
/// </summary>
internal static class ManagementPortal
{
    public const string HomeRoute = "/management";

    public const string NoAccessRoute = "/management/no-access";

    public const string ContactEmail = "website@bowlneba.com";

    /// <summary>
    /// Passes for a signed-in person who may open at least one module or use a tool. Guards Home and the account menu link alone, and
    /// only on the website: an API endpoint guarded by it would let one module's holder into every other.
    /// </summary>
    public const string AccessPolicy = "CanAccessManagementPortal";

    /// <summary>Passes for nobody. Guards every portal address that no module owns.</summary>
    public const string RefuseAllPolicy = "ManagementPortalRefuseAll";

    public static bool Contains(PathString path) => path.StartsWithSegments(HomeRoute, StringComparison.OrdinalIgnoreCase);
}