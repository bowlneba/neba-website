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
    internal const string TournamentPagePolicy = "tournament-page";

    private const string UnknownIp = "unknown";

    extension(IServiceCollection services)
    {
        internal void AddRateLimiting(IConfiguration config)
        {
            var publicLimit = config.GetLimit(string.Empty, 100, 60);

            // Authenticated callers aren't meaningfully limited by this policy - they get a high
            // ceiling that only exists to blunt a compromised/malicious authenticated client, not
            // to constrain normal usage. Partitioned per-user (see below) rather than per-IP,
            // since every request from Neba.Website.Server arrives here as one server-to-server
            // connection - partitioning authenticated traffic by IP would still lump every signed-in
            // user behind that one connection into a single shared bucket.
            var authenticatedLimit = config.GetLimit("Authenticated", 1000, 60);

            // The forgot-password form sends email, so it gets a much tighter limit than the public default.
            var passwordRecoveryLimit = config.GetLimit("PasswordRecovery", 5, 900);

            // The public bowler search runs on every pause in typing, so it gets a tighter limit than the public default.
            var bowlerSearchLimit = config.GetLimit("BowlerSearch", 60, 60);

            // A code is six digits, so the second sign-in step gets its own tight limit on top of account lockout.
            var twoFactorSignInLimit = config.GetLimit("TwoFactorSignIn", 10, 300);
            var recentTwoFactorCodeLimit = config.GetLimit("RecentTwoFactorCode", 10, 300);

            // A bowling center's visitors share one address, and a full squad opens the tournament's page at once.
            var tournamentPageLimit = config.GetLimit("TournamentPage", 600, 60);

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

                // RemoteIpAddress is the visitor's address once the website forwards X-Forwarded-For
                // (UseForwardedHeaders rewrites it).
                options.AddPolicy(PasswordRecoveryPolicy,
                    context => FixedWindow($"password-recovery:{ClientIp(context)}", passwordRecoveryLimit));

                options.AddPolicy(TwoFactorSignInPolicy,
                    context => FixedWindow($"two-factor-sign-in:{ClientIp(context)}", twoFactorSignInLimit));

                options.AddPolicy(RecentTwoFactorCodePolicy,
                    context => RecentTwoFactorCodePartition(context, recentTwoFactorCodeLimit));

                options.AddPolicy(BowlerSearchPolicy,
                    context => BowlerSearchPartition(context, bowlerSearchLimit, authenticatedLimit));

                options.AddPolicy(TournamentPagePolicy,
                    context => TournamentPagePartition(context, tournamentPageLimit, authenticatedLimit));

                options.AddPolicy(PublicPolicy,
                    context => PublicPartition(context, publicLimit, authenticatedLimit));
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

    private static RateLimitPartition<string> RecentTwoFactorCodePartition(HttpContext context, Limit limit)
    {
        // The caller is signed in, so one office address does not share a bucket.
        var userId = SignedInClaim(context, JwtRegisteredClaimNames.Sub)
            ?? SignedInClaim(context, ClaimTypes.NameIdentifier);
        var key = userId is not null
            ? $"recent-two-factor-code:user:{userId}"
            : $"recent-two-factor-code:{ClientIp(context)}";

        return FixedWindow(key, limit);
    }

    private static RateLimitPartition<string> BowlerSearchPartition(
        HttpContext context, Limit anonymousLimit, Limit authenticatedLimit)
    {
        // Staff pickers search too, and staff at one venue share an address, so a signed-in caller
        // gets their own bucket at the authenticated ceiling.
        var userId = SignedInClaim(context, ClaimTypes.NameIdentifier);

        return userId is not null
            ? FixedWindow($"bowler-search:user:{userId}", authenticatedLimit)
            : FixedWindow($"bowler-search:{ClientIp(context)}", anonymousLimit);
    }

    private static RateLimitPartition<string> TournamentPagePartition(
        HttpContext context, Limit anonymousLimit, Limit authenticatedLimit)
    {
        var userId = SignedInClaim(context, ClaimTypes.NameIdentifier);

        return userId is not null
            ? FixedWindow($"tournament-page:user:{userId}", authenticatedLimit)
            : FixedWindow($"tournament-page:{ClientIp(context)}", anonymousLimit);
    }

    private static RateLimitPartition<string> PublicPartition(
        HttpContext context, Limit anonymousLimit, Limit authenticatedLimit)
    {
        // A missing NameIdentifier claim on an authenticated principal shouldn't happen
        // in practice (every issued token carries it), but falling back to "unknown"
        // would pool every such caller into one shared bucket instead of limiting them
        // individually. Fall through to the anonymous per-IP partition instead, which
        // still isolates callers from each other even without a user id to key on.
        var userId = SignedInClaim(context, ClaimTypes.NameIdentifier);

        return userId is not null
            ? FixedWindow($"user:{userId}", authenticatedLimit)
            : FixedWindow($"ip:{ClientIp(context)}", anonymousLimit);
    }

    private static string? SignedInClaim(HttpContext context, string claimType)
        => context.User.Identity?.IsAuthenticated == true
            ? context.User.FindFirstValue(claimType)
            : null;

    internal static string ClientIp(HttpContext context)
        => context.Connection.RemoteIpAddress?.ToString() ?? UnknownIp;

    private static RateLimitPartition<string> FixedWindow(string key, Limit limit)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit.Permits,
            Window = TimeSpan.FromSeconds(limit.WindowSeconds),
            QueueLimit = 0,
        });

    private static Limit GetLimit(this IConfiguration config, string prefix, int defaultPermits, int defaultWindowSeconds)
        => new(
            config.GetPositiveInt($"{prefix}PermitLimit", defaultPermits),
            config.GetPositiveInt($"{prefix}WindowSeconds", defaultWindowSeconds));

    private static int GetPositiveInt(this IConfiguration config, string name, int defaultValue)
    {
        var value = config.GetValue($"RateLimiting:{name}", defaultValue);

        return value > 0
            ? value
            : throw new InvalidOperationException(
                $"RateLimiting:{name} must be greater than zero (configured value: {value}).");
    }

    private readonly record struct Limit(int Permits, int WindowSeconds);
}