using Microsoft.Extensions.Primitives;

using Neba.Api.Security;

namespace Neba.Api.Compression;

internal static class ResponseCompressionConfiguration
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers Zstandard, Brotli and Gzip response compression.
        /// </summary>
        public IServiceCollection AddPublicResponseCompression()
        {
            // TLS ends at the Container Apps ingress, and the forwarded headers then mark the request HTTPS.
            services.AddResponseCompression(options => options.EnableForHttps = true);

            return services;
        }
    }

    extension(IApplicationBuilder app)
    {
        /// <summary>
        /// Compresses responses to anonymous GET requests only.
        /// </summary>
        /// <remarks>
        /// The size of a compressed response over HTTPS can leak what is in it (BREACH). Sign-in and token
        /// responses are POSTs, and signed-in callers send credentials (a header, a cookie, or the background jobs
        /// dashboard's query string token), so neither is ever compressed.
        /// </remarks>
        public IApplicationBuilder UsePublicResponseCompression()
            => app.UseWhen(
                context => IsAnonymousRead(context.Request),
                branch => branch.UseResponseCompression());
    }

    private static bool IsAnonymousRead(HttpRequest request)
        => HttpMethods.IsGet(request.Method)
            && StringValues.IsNullOrEmpty(request.Headers.Authorization)
            && StringValues.IsNullOrEmpty(request.Headers.Cookie)
            && !request.Query.ContainsKey(SecurityConfiguration.AccessTokenQueryParameterName);
}