using System.Text;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.Api.Security.TwoFactor;

using Npgsql;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Security;

internal static class SecurityConfiguration
{
    // Used by endpoints that require any authenticated user (no specific role) — see
    // LogoutEndpoint and GetCurrentUserEndpoint, which call Policies(AuthenticatedPolicy).
    public const string AuthenticatedPolicy = "Authenticated";

    // The Hangfire dashboard is a browser-navigated page, not an API call — see the two auth
    // fallbacks wired below (query-string token, cookie scheme) that exist only to make it usable
    // in a browser.
    private const string BackgroundJobsDashboardPath = "/background-jobs";
    internal const string AccessTokenQueryParameterName = "access_token";

    private static readonly TimeSpan ResetTokenLifespan = TimeSpan.FromHours(1);
    private static readonly TimeSpan InviteTokenLifespan = TimeSpan.FromDays(1);
    private static readonly TimeSpan LegacyTokenLifespan = TimeSpan.FromDays(1);

    // Combines JWT bearer (used for normal API calls) and cookie auth (recognizes a Webmaster
    // already signed in to the website, see Neba.Website.Server's AddAccountServices) behind one
    // default scheme, since the Hangfire dashboard filter just reads HttpContext.User.
    private const string CombinedAuthenticationScheme = "JwtOrCookie";

    // Shared with Neba.Website.Server's AddAccountServices — same cookie name (and, per
    // StorageConfiguration.DataProtectionApplicationName, the same Data Protection application
    // name) so a ticket the website encrypts can be decrypted here. Keep both in sync if either
    // changes.
    internal const string SharedAuthCookieName = ".Neba.Auth";

    private static void ConfigureSecurityDbContext(IServiceProvider sp, DbContextOptionsBuilder options)
    {
        var dataSource = sp.GetRequiredService<NpgsqlDataSource>();
        options
            .UseNpgsql(dataSource, npgsql => npgsql
                .MigrationsHistoryTable(
                    SecurityDbContext.MigrationsHistoryTableName,
                    SecurityDbContext.Schema
                )
                .EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorCodesToAdd: null))
            .UseSnakeCaseNamingConvention();

        // Registered by AddAuditing(). Without it the SecurityDbContext opt-in list in
        // AuditingConfiguration never runs and user, role and claim changes go unaudited.
        // Optional so hosts that exercise only authorization (no audit store) still build.
        if (sp.GetService<PooledAuditSaveChangesInterceptor>() is { } audit)
        {
            options.AddInterceptors(audit);
        }
    }

    private static JwtSettings ReadJwtSettings(IConfiguration configuration)
    {
        var jwtSettings = configuration
            .GetSection("JwtSettings")
            .Get<JwtSettings>()
            ?? throw new InvalidOperationException("JwtSettings configuration section is missing.");

        if (string.IsNullOrWhiteSpace(jwtSettings.SigningKey))
            throw new InvalidOperationException("JwtSettings:SigningKey must not be empty.");

        return Encoding.UTF8.GetByteCount(jwtSettings.SigningKey) < 32
            ? throw new InvalidOperationException("JwtSettings:SigningKey must be at least 32 bytes (256 bits) for HMAC-SHA256.")
            : jwtSettings;
    }

    private static WebsiteSettings ReadWebsiteSettings(IConfiguration configuration)
    {
        var websiteSettings = configuration
            .GetSection("WebsiteSettings")
            .Get<WebsiteSettings>()
            ?? throw new InvalidOperationException("WebsiteSettings configuration section is missing.");

        return string.IsNullOrWhiteSpace(websiteSettings.BaseUrl)
            ? throw new InvalidOperationException("WebsiteSettings:BaseUrl must not be empty.")
            : websiteSettings;
    }

    // Cookie auth exists only for the dashboard. The website's cookie slides for seven days and its claims do not
    // change when a session is revoked, so no other path may read it.
    private static string SelectAuthenticationScheme(HttpContext context)
        => context.Request.Path.StartsWithSegments(BackgroundJobsDashboardPath, StringComparison.Ordinal)
            && !context.Request.Headers.ContainsKey("Authorization")
            && !context.Request.Query.ContainsKey(AccessTokenQueryParameterName)
                ? CookieAuthenticationDefaults.AuthenticationScheme
                : JwtBearerDefaults.AuthenticationScheme;

    // The Hangfire dashboard (/background-jobs) is a plain browser-navigated page,
    // not an API call the website's Refit clients attach a bearer token to, so it
    // has no other way to authenticate a linked-to visit. Scoped narrowly to that
    // one path so token-in-URL isn't accepted anywhere else in the API (query
    // strings end up in server logs/browser history, unlike an Authorization header).
    private static Task ReadDashboardAccessTokenAsync(MessageReceivedContext context)
    {
        if (context.Request.Path.StartsWithSegments(BackgroundJobsDashboardPath, StringComparison.Ordinal))
        {
            var token = context.Request.Query[AccessTokenQueryParameterName];
            if (!string.IsNullOrEmpty(token))
            {
                context.Token = token;
            }
        }

        return Task.CompletedTask;
    }

    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddSecurity()
        {
            builder.Services.AddDbContext<SecurityDbContext>(ConfigureSecurityDbContext);

            builder.Services
                .AddIdentity<ApplicationUser, ApplicationRole>(options =>
                {
                    options.Password.RequireDigit = true;
                    options.Password.RequiredLength = 8;
                    options.Password.RequireNonAlphanumeric = false;
                    options.SignIn.RequireConfirmedEmail = true;
                    options.User.RequireUniqueEmail = true;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                })
                .AddEntityFrameworkStores<SecurityDbContext>()
                .AddDefaultTokenProviders()
                .AddTokenProvider<InviteTokenProvider>(InviteTokenProvider.ProviderName)
                .AddTokenProvider<ResetTokenProvider>(ResetTokenProvider.ProviderName)
                .AddTwoFactorSignIn();

            // The default provider backs links emailed before the Reset and Invite providers existed, so it keeps
            // the one-day lifespan those links were sent with. Each provider has its own options type, so the
            // lifespans do not affect each other.
            builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = LegacyTokenLifespan);
            builder.Services.Configure<ResetTokenProviderOptions>(o =>
            {
                o.Name = ResetTokenProvider.ProviderName;
                o.TokenLifespan = ResetTokenLifespan;
            });
            // A distinct Name gives each provider its own data-protection purpose, so a reset token cannot be
            // passed off as an invite token (or the reverse) to borrow the other's lifespan.
            builder.Services.Configure<InviteTokenProviderOptions>(o =>
            {
                o.Name = InviteTokenProvider.ProviderName;
                o.TokenLifespan = InviteTokenLifespan;
            });

            var jwtSettings = ReadJwtSettings(builder.Configuration);

            builder.Services.AddSingleton(jwtSettings);
            builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
            builder.Services.AddScoped<IPermissionDenialReader, PermissionDenialReader>();
            builder.Services.AddScoped<LockedUserTransaction>();
            builder.Services.AddScoped<SecondFactorVerifier>();
            builder.Services.AddScoped<SessionStarter>();
            builder.Services.AddScoped<TwoFactorRemover>();
            builder.Services.AddScoped<TwoFactorNotifier>();

            var websiteSettings = ReadWebsiteSettings(builder.Configuration);

            builder.Services.AddSingleton(websiteSettings);

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = CombinedAuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddPolicyScheme(CombinedAuthenticationScheme, "JWT or Cookie", options =>
                    // A dashboard visit with neither a bearer header nor the query-string token falls back to the
                    // website's auth cookie. Every other request is judged by its bearer token alone.
                    options.ForwardDefaultSelector = SelectAuthenticationScheme)
                .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
                    // Same scheme name, cookie name, and Data Protection application name
                    // (StorageConfiguration.DataProtectionApplicationName) as Neba.Website.Server's
                    // AddAccountServices, so a ticket the website encrypts can be decrypted here —
                    // this scheme is never challenged directly (see ForwardDefaultSelector above),
                    // it only ever reads a cookie the website already issued.
                    options.Cookie.Name = SharedAuthCookieName)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(jwtSettings.SigningKey))
                    };

                    options.Events = new JwtBearerEvents { OnMessageReceived = ReadDashboardAccessTokenAsync };
                });

            builder.Services
                .AddAuthorizationBuilder()
                .AddPolicy(AuthenticatedPolicy, policy => policy.RequireAuthenticatedUser())
                .AddNebaPolicies();

            builder.Services
                .AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>()
                .AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>()
                .AddScoped<IStoredSessionReader, StoredSessionReader>()
                .AddScoped<IAuthorizationHandler, RecentTwoFactorCodeAuthorizationHandler>()
                .AddSingleton<IAuthorizationMiddlewareResultHandler, RecentTwoFactorCodeAuthorizationResultHandler>();

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public async Task<WebApplication> UseSecurityInfrastructureAsync()
        {
            app.UseAuthentication();
            app.UseAuthorization();

            // Keeps each role's permission claims (AspNetRoleClaims) in sync with the RolePermissions
            // mapping in SecurityRoleSeeder, so adding a new Permissions value takes effect for existing
            // roles/users on the next app restart without a manual DB edit.
            await using (var seedScope = app.Services.CreateAsyncScope())
            {
                var roleManager = seedScope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
                var seedLogger = seedScope.ServiceProvider.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Neba.Api.Security.Infrastructure.SecurityRoleSeeder");
                await SecurityRoleSeeder.SeedAsync(roleManager, seedLogger);

                // The role list is cached in the persistent L2 cache and survives restarts, so a seeder
                // change to role grants must evict it or readers see the old grants for up to an hour.
                var cache = seedScope.ServiceProvider.GetRequiredService<IFusionCache>();
                await cache.RemoveByTagAsync("neba:security:roles");
            }

            return app;
        }
    }
}