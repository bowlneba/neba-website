using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mime;
using System.Security.Claims;
using System.Threading.RateLimiting;

using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Neba.Api.RateLimiting;

internal static class RateLimitingConfiguration
{
    internal const string PublicPolicy = "public";
    internal const string PasswordRecoveryPolicy = "password-recovery";
    internal const string BowlerSearchPolicy = "bowler-search";
    internal const string TwoFactorSignInPolicy = "two-factor-sign-in";
    internal const string RecentTwoFactorCodePolicy = "recent-two-factor-code";

    private const string UnknownIp = "unknown";

    extension(IServiceCollection services)
    {
        internal void AddRateLimiting(IConfiguration config)
        {
            var permitLimit = config.GetPositiveInt("PermitLimit", 100);
            var windowSeconds = config.GetPositiveInt("WindowSeconds", 60);

            // Authenticated callers aren't meaningfully limited by this policy - they get a high
            // ceiling that only exists to blunt a compromised/malicious authenticated client, not
            // to constrain normal usage. Partitioned per-user (see below) rather than per-IP,
            // since every request from Neba.Website.Server arrives here as one server-to-server
            // connection - partitioning authenticated traffic by IP would still lump every signed-in
            // user behind that one connection into a single shared bucket.
            var authenticatedPermitLimit = config.GetPositiveInt("AuthenticatedPermitLimit", 1000);
            var authenticatedWindowSeconds = config.GetPositiveInt("AuthenticatedWindowSeconds", 60);

            // The forgot-password form sends email, so it gets a much tighter limit than the public default.
            var passwordRecoveryPermitLimit = config.GetPositiveInt("PasswordRecoveryPermitLimit", 5);
            var passwordRecoveryWindowSeconds = config.GetPositiveInt("PasswordRecoveryWindowSeconds", 900);

            // The public bowler search runs on every pause in typing, so it gets a tighter limit than the public default.
            var bowlerSearchPermitLimit = config.GetPositiveInt("BowlerSearchPermitLimit", 60);
            var bowlerSearchWindowSeconds = config.GetPositiveInt("BowlerSearchWindowSeconds", 60);

            // A code is six digits, so the second sign-in step gets its own tight limit on top of account lockout.
            var twoFactorSignInPermitLimit = config.GetPositiveInt("TwoFactorSignInPermitLimit", 10);
            var twoFactorSignInWindowSeconds = config.GetPositiveInt("TwoFactorSignInWindowSeconds", 300);
            var recentTwoFactorCodePermitLimit = config.GetPositiveInt("RecentTwoFactorCodePermitLimit", 10);
            var recentTwoFactorCodeWindowSeconds = config.GetPositiveInt("RecentTwoFactorCodeWindowSeconds", 300);

            // Trust X-Forwarded-For only from RFC 1918 private networks (Azure load balancers
            // and Container Apps infrastructure). RemoteIpAddress is rewritten by
            // UseForwardedHeaders() before it reaches the rate limiter.
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
                // The website adds the visitor's IP and the API's ingress then appends the website's. With the
                // default limit of 1 the app would read only the website's address, and every visitor would share
                // one rate-limit bucket. Without a limit, the middleware walks the chain right to left and stops at
                // the first address outside the networks below, so a spoofed entry from outside is never trusted.
                options.ForwardLimit = null;
#pragma warning disable S1313 // RFC 1918 private ranges — Azure load balancers and Container Apps infrastructure
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("10.0.0.0"), 8));
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("172.16.0.0"), 12));
                options.KnownIPNetworks.Add(new System.Net.IPNetwork(IPAddress.Parse("192.168.0.0"), 16));
#pragma warning restore S1313
            });

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.OnRejected = async (context, cancellationToken) =>
                {
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                    }

                    await context.HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status429TooManyRequests,
                            Title = "Too Many Requests",
                            Detail = "Rate limit exceeded. Please retry after the specified time.",
                        },
                        options: null,
                        contentType: MediaTypeNames.Application.ProblemJson,
                        cancellationToken);
                };

                options.AddPolicy(PasswordRecoveryPolicy, context =>
                {
                    // RemoteIpAddress is the visitor's address once the website forwards X-Forwarded-For
                    // (UseForwardedHeaders rewrites it).
                    var ip = context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp;

                    return RateLimitPartition.GetFixedWindowLimiter($"password-recovery:{ip}",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = passwordRecoveryPermitLimit,
                            Window = TimeSpan.FromSeconds(passwordRecoveryWindowSeconds),
                            QueueLimit = 0,
                        });
                });

                options.AddPolicy(TwoFactorSignInPolicy, context =>
                {
                    var ip = context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp;

                    return RateLimitPartition.GetFixedWindowLimiter($"two-factor-sign-in:{ip}",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = twoFactorSignInPermitLimit,
                            Window = TimeSpan.FromSeconds(twoFactorSignInWindowSeconds),
                            QueueLimit = 0,
                        });
                });

                options.AddPolicy(RecentTwoFactorCodePolicy, context =>
                {
                    // The caller is signed in, so one office address does not share a bucket.
                    var userId = context.User.Identity?.IsAuthenticated == true
                        ? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                            ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        : null;
                    var key = userId is not null
                        ? $"recent-two-factor-code:user:{userId}"
                        : $"recent-two-factor-code:{context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp}";

                    return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = recentTwoFactorCodePermitLimit,
                        Window = TimeSpan.FromSeconds(recentTwoFactorCodeWindowSeconds),
                        QueueLimit = 0,
                    });
                });

                options.AddPolicy(BowlerSearchPolicy, context =>
                {
                    // Staff pickers search too, and staff at one venue share an address, so a signed-in caller
                    // gets their own bucket at the authenticated ceiling.
                    var userId = context.User.Identity?.IsAuthenticated == true
                        ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        : null;

                    if (userId is not null)
                    {
                        return RateLimitPartition.GetFixedWindowLimiter($"bowler-search:user:{userId}",
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = authenticatedPermitLimit,
                                Window = TimeSpan.FromSeconds(authenticatedWindowSeconds),
                                QueueLimit = 0,
                            });
                    }

                    var ip = context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp;

                    return RateLimitPartition.GetFixedWindowLimiter($"bowler-search:{ip}",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = bowlerSearchPermitLimit,
                            Window = TimeSpan.FromSeconds(bowlerSearchWindowSeconds),
                            QueueLimit = 0,
                        });
                });

                options.AddPolicy(PublicPolicy, context =>
                {
                    var userId = context.User.Identity?.IsAuthenticated == true
                        ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        : null;

                    // A missing NameIdentifier claim on an authenticated principal shouldn't happen
                    // in practice (every issued token carries it), but falling back to "unknown"
                    // would pool every such caller into one shared bucket instead of limiting them
                    // individually. Fall through to the anonymous per-IP partition instead, which
                    // still isolates callers from each other even without a user id to key on.
                    if (userId is not null)
                    {
                        return RateLimitPartition.GetFixedWindowLimiter($"user:{userId}",
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = authenticatedPermitLimit,
                                Window = TimeSpan.FromSeconds(authenticatedWindowSeconds),
                                QueueLimit = 0,
                            });
                    }

                    var ip = context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp;

                    return RateLimitPartition.GetFixedWindowLimiter($"ip:{ip}",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = TimeSpan.FromSeconds(windowSeconds),
                            QueueLimit = 0,
                        });
                });
            });
        }
    }

    extension(IEndpointConventionBuilder builder)
    {
        // FastEndpoints applies a group's conventions after the endpoint's own, and the limiter reads the last
        // policy on the endpoint, so a plain RequireRateLimiting loses to the group's "public" policy.
        internal IEndpointConventionBuilder RequireOwnRateLimiting(string policyName)
        {
            builder.Finally(endpoint => endpoint.Metadata.Add(new EnableRateLimitingAttribute(policyName)));

            return builder;
        }
    }

    private static int GetPositiveInt(this IConfiguration config, string name, int defaultValue)
    {
        var value = config.GetValue($"RateLimiting:{name}", defaultValue);

        return value > 0
            ? value
            : throw new InvalidOperationException(
                $"RateLimiting:{name} must be greater than zero (configured value: {value}).");
    }
}