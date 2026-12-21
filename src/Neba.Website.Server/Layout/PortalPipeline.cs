namespace Neba.Website.Server.Layout;

#pragma warning disable CA1708 // Identifiers should differ by more than case

/// <summary>
/// The middleware both portals share. Each takes the portal's own test for which addresses it covers.
/// </summary>
internal static class PortalPipeline
{
    extension(WebApplication app)
    {
        /// <summary>Keeps every response of a portal out of caches and search engines, redirects and refusals included.</summary>
        public void UsePortalHeaders(Func<PathString, bool> contains)
            => app.Use((context, next) =>
            {
                if (contains(context.Request.Path))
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

        /// <summary>
        /// Shows <paramref name="noAccessRoute"/> in place of a portal page that was refused, under the refused address.
        /// <c>UseRouting</c> must come after this.
        /// </summary>
        public void UsePortalNoAccessPage(Func<PathString, bool> contains, string noAccessRoute)
            => app.UseWhen(
                context => contains(context.Request.Path),
                branch => branch.UseStatusCodePagesWithReExecute(noAccessRoute, createScopeForStatusCodePages: true));
    }
}