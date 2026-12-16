using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Management.TaxReporting.Earnings;
using Neba.Website.Server.Management.TaxReporting.Filing;
using Neba.Website.Server.Management.Users;

namespace Neba.Website.Server.Management;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// Wires the Management Portal: its modules, its policies, and the refusal of every address a person may not open.
/// </summary>
internal static class ManagementPortalConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Call after <c>AddAccountServices</c>, which sets up the cookie. Only tests pass
        /// <paramref name="catalog"/>.
        /// </summary>
        public IServiceCollection AddManagementPortal(ManagementModuleCatalog? catalog = null)
        {
            catalog ??= ManagementModuleCatalog.Create();

            services.AddSingleton(catalog);
            services.AddScoped<WaitingWorkLoader>();
            services.AddScoped<IWaitingWorkSource, BowlerAddressWaitingWork>();
            services.AddScoped<IWaitingWorkSource, TaxEarningsWaitingWork>();
            services.AddScoped<IWaitingWorkSource, TaxFilingWaitingWork>();
            services.AddScoped<IWaitingWorkSource, UserWaitingWork>();

            services.AddAuthorizationBuilder()
                .AddPolicy(ManagementPortal.AccessPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(context => catalog.AnyVisibleTo(context.User)))
                .AddPolicy(ManagementPortal.RefuseAllPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(_ => false));

            services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

                options.Events.OnRedirectToAccessDenied = context => ManagementPortal.Contains(context.Request.Path)
                    ? RefuseAsync(context.HttpContext)
                    : redirectToAccessDenied(context);
            });

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Sets the portal's response headers, and gives portal addresses the no-access page and every other address
        /// the not-found page. <c>UseRouting</c> must come after this: a page shown in place of another has to be
        /// routed again, and with the routing that <see cref="WebApplication"/> adds on its own, at the start of the
        /// pipeline, the response would be a blank 404.
        /// </summary>
        public WebApplication UseManagementPortalStatusPages()
        {
            app.Use((context, next) =>
            {
                if (ManagementPortal.Contains(context.Request.Path))
                {
                    context.Response.OnStarting(() =>
                    {
                        context.Response.Headers.CacheControl = "no-store";
                        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";

                        return Task.CompletedTask;
                    });
                }

                return next(context);
            });

            app.UseWhen(
                context => ManagementPortal.Contains(context.Request.Path),
                branch => branch.UseStatusCodePagesWithReExecute(ManagementPortal.NoAccessRoute, createScopeForStatusCodePages: true));

            app.UseWhen(
                context => !ManagementPortal.Contains(context.Request.Path),
                branch => branch.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true));

            return app;
        }

        /// <summary>
        /// Gives each portal page the policy of the module that owns its address, whatever the page itself declares,
        /// and refuses a page that no module owns. Then refuses every portal address that has no page, so it answers
        /// as a forbidden one does. One call, so that losing the lock also loses the refusal, which Playwright checks.
        /// </summary>
        public void MapManagementPortal(RazorComponentsEndpointConventionBuilder pages)
        {
            var catalog = app.Services.GetRequiredService<ManagementModuleCatalog>();

            pages.Add(endpoint => Lock(endpoint, catalog));

            app.MapManagementPortalFallback();
        }

        internal void MapManagementPortalFallback()
            => app.Map(ManagementPortal.HomeRoute + "/{**path}", () => Results.StatusCode(StatusCodes.Status403Forbidden))
                .RequireAuthorization(ManagementPortal.RefuseAllPolicy);
    }

    internal static void Lock(EndpointBuilder endpoint, ManagementModuleCatalog catalog)
    {
        var route = "/" + (endpoint as RouteEndpointBuilder)?.RoutePattern.RawText?.TrimStart('/');

        if (!ManagementPortal.Contains(route))
        {
            return;
        }

        endpoint.Metadata.Add(PolicyFor(route, catalog));
    }

    private static AuthorizeAttribute PolicyFor(string route, ManagementModuleCatalog catalog)
    {
        if (route.Equals(ManagementPortal.NoAccessRoute, StringComparison.OrdinalIgnoreCase))
        {
            return new AuthorizeAttribute();
        }

        if (route.Equals(ManagementPortal.HomeRoute, StringComparison.OrdinalIgnoreCase))
        {
            return new AuthorizeAttribute(ManagementPortal.AccessPolicy);
        }

        return new AuthorizeAttribute(catalog.FindOwner(route)?.Permission.PolicyName ?? ManagementPortal.RefuseAllPolicy);
    }

    internal static Task RefuseAsync(HttpContext context)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<ManagementModuleCatalog>>();
        logger.LogManagementPortalRefused(context.User.FindFirstValue(ClaimTypes.NameIdentifier), context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    }
}

internal static partial class ManagementPortalLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "The Management Portal refused user {UserId} at {Path}")]
    public static partial void LogManagementPortalRefused(
        this ILogger<ManagementModuleCatalog> logger, string? userId, PathString path);
}