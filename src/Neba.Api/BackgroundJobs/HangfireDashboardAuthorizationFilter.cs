using System.Security.Claims;

using Hangfire.Community.Dashboard.JobsInsights;
using Hangfire.Dashboard;

using Neba.Api.Contracts.Security;

namespace Neba.Api.BackgroundJobs;

internal sealed class HangfireApiDashboardAuthorizationFilter
    : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
        => !IsRefusedPath(context.Request.Path) && Authorize(context.GetHttpContext().User);

    /// <summary>
    /// Job Insights' admin paths, refused to everyone. Its <c>cleanup</c> deletes stored results on a plain GET,
    /// with no read-only check, and no dashboard page calls it.
    /// </summary>
    internal static bool IsRefusedPath(string path)
        => path.StartsWith($"{JobsInsightsExtension.RouteBase}/api/admin/", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Split out from <see cref="Authorize(DashboardContext)"/> so authorization logic can be unit
    /// tested directly against a <see cref="ClaimsPrincipal"/> — Hangfire's <see cref="DashboardContext"/>
    /// has no parameterless constructor and cannot be constructed or mocked in a unit test.
    /// </summary>
    internal static bool Authorize(ClaimsPrincipal user)
        => user.HasAnyPermission([Permissions.ViewBackgroundJobsDashboard]);

    /// <summary>
    /// Whether <paramref name="user"/> may trigger, requeue or delete jobs. Without it the dashboard is read-only.
    /// A static on a <see cref="ClaimsPrincipal"/> for the same testing reason as <see cref="Authorize(ClaimsPrincipal)"/>.
    /// </summary>
    internal static bool CanTrigger(ClaimsPrincipal user)
        => user.HasAnyPermission([Permissions.TriggerBackgroundJobs]);
}