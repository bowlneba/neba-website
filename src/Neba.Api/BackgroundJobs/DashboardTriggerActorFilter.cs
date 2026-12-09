using Hangfire.Client;
using Hangfire.Server;

using Neba.Api.Identity;
using Neba.Api.Security;

namespace Neba.Api.BackgroundJobs;

/// <summary>
/// Records who started a job with Trigger now on the dashboard, and makes that person the audit actor while it runs. Hangfire
/// stores no user, and the API audit skips the dashboard path. Same capture-then-restore pattern as
/// <see cref="CorrelationIdJobFilter"/>. A job that sets its own actor (<c>LegacyActor.EnterActorScope</c>) still
/// overrides it inside the job. Requeue and delete change an existing job's state and never reach this filter, so they
/// record no actor.
/// </summary>
internal sealed class DashboardTriggerActorFilter(IHttpContextAccessor httpContextAccessor)
    : IClientFilter, IServerFilter
{
    internal const string ParameterName = "TriggeredBy";
    private const string ScopeItemKey = "DashboardTriggerActorFilter.Scope";

    public void OnCreating(CreatingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (TriggeredBy(httpContextAccessor.HttpContext) is { } userId)
        {
            context.SetJobParameter(ParameterName, userId);
        }
    }

    public void OnCreated(CreatedContext context)
    {
        // No-op: nothing left to do once the job has been created.
    }

    public void OnPerforming(PerformingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var userId = context.GetJobParameter<string>(ParameterName, allowStale: true);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            context.Items[ScopeItemKey] = AmbientActorContext.SetActor(userId);
        }
    }

    public void OnPerformed(PerformedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Items.TryGetValue(ScopeItemKey, out var scope) && scope is IDisposable disposable)
        {
            disposable.Dispose();
            context.Items.Remove(ScopeItemKey);
        }
    }

    /// <summary>The signed-in user's id for a dashboard request; otherwise null. Split out for tests.</summary>
    internal static string? TriggeredBy(HttpContext? httpContext)
        => httpContext is not null
            // The dashboard is a mapped branch: PathBase holds /background-jobs and Path the rest, so check both.
            && httpContext.Request.PathBase.Add(httpContext.Request.Path)
                .StartsWithSegments(BackgroundJobsConfiguration.DashboardPath, StringComparison.OrdinalIgnoreCase)
            && httpContext.User.Identity?.IsAuthenticated == true
                ? httpContext.User.CallerUserId?.ToString()
                : null;
}