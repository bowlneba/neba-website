using System.Security.Claims;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

using Neba.Website.Server.Layout;

namespace Neba.Website.Server.Tournaments.Portal;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// Wires the Tournament Portal: its areas, its policies, and the refusal of every address a person may not open.
/// </summary>
internal static class TournamentPortalConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Call after <c>AddAccountServices</c>, which sets up the cookie. Only tests pass <paramref name="catalog"/>.
        /// </summary>
        public IServiceCollection AddTournamentPortal(TournamentAreaCatalog? catalog = null)
        {
            catalog ??= TournamentAreaCatalog.Create();

            services.AddSingleton(catalog);
            services.AddScoped<PortalTournamentLoader>();

            services.AddAuthorizationBuilder()
                .AddPolicy(TournamentPortal.AccessPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(context => catalog.CanOpenOverview(context.User)))
                .AddPolicy(TournamentPortal.RefuseAllPolicy, policy => policy
                    .RequireAuthenticatedUser()
                    .RequireAssertion(_ => false));

            services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

                options.Events.OnRedirectToAccessDenied = context => TournamentPortal.Contains(context.Request.Path)
                    ? RefuseAsync(context.HttpContext)
                    : redirectToAccessDenied(context);
            });

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// Sets the portal's response headers, and gives its addresses the no-access page. Call after
        /// <c>UseManagementPortalStatusPages</c>, whose not-found page then never sees a refusal that this one has
        /// answered, and before <c>UseRouting</c>.
        /// </summary>
        public WebApplication UseTournamentPortalStatusPages()
        {
            app.UsePortalHeaders(TournamentPortal.Contains);
            app.UsePortalNoAccessPage(TournamentPortal.Contains, TournamentPortal.NoAccessRoute);

            return app;
        }

        /// <summary>
        /// Gives each portal page the policy of the area that owns its address, whatever the page itself declares, and
        /// refuses a page that no area owns. Then refuses every portal address that has no page.
        /// </summary>
        public void MapTournamentPortal(RazorComponentsEndpointConventionBuilder pages)
        {
            var catalog = app.Services.GetRequiredService<TournamentAreaCatalog>();

            pages.Add(endpoint => Lock(endpoint, catalog));

            app.MapTournamentPortalFallback();
        }

        internal void MapTournamentPortalFallback()
            => app.Map(TournamentPortal.HomeRoute + "/{**path}", () => Results.StatusCode(StatusCodes.Status403Forbidden))
                .RequireAuthorization(TournamentPortal.RefuseAllPolicy);
    }

    internal static void Lock(EndpointBuilder endpoint, TournamentAreaCatalog catalog)
    {
        var route = "/" + (endpoint as RouteEndpointBuilder)?.RoutePattern.RawText?.TrimStart('/');

        if (!TournamentPortal.Contains(route))
        {
            return;
        }

        endpoint.Metadata.Add(PolicyFor(route, catalog));
    }

    private static AuthorizeAttribute PolicyFor(string route, TournamentAreaCatalog catalog)
    {
        if (route.Equals(TournamentPortal.NoAccessRoute, StringComparison.OrdinalIgnoreCase))
        {
            return new AuthorizeAttribute();
        }

        // False for an address below the no-access page, which nothing owns.
        if (!TournamentPortal.TryRead(route, out _, out var areaPath))
        {
            return new AuthorizeAttribute(TournamentPortal.RefuseAllPolicy);
        }

        var policy = areaPath.Length == 0
            ? TournamentPortal.AccessPolicy
            : catalog.FindOwner(areaPath)?.Permission.PolicyName ?? TournamentPortal.RefuseAllPolicy;

        return new AuthorizeAttribute(policy);
    }

    internal static Task RefuseAsync(HttpContext context)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<TournamentAreaCatalog>>();
        logger.LogTournamentPortalRefused(context.User.FindFirstValue(ClaimTypes.NameIdentifier), context.Request.Path);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    }
}

internal static partial class TournamentPortalLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "The Tournament Portal refused user {UserId} at {Path}")]
    public static partial void LogTournamentPortalRefused(
        this ILogger<TournamentAreaCatalog> logger, string? userId, PathString path);
}