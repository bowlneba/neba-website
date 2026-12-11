using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using ErrorOr;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Login;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Email;
using Neba.Api.RateLimiting;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.GetUser;
using Neba.Api.Security.GetUserCounts;
using Neba.Api.Security.ListUsers;
using Neba.Api.Security.Login;
using Neba.Api.Security.RefreshToken;
using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;
using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;
using Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;
using Neba.Api.Security.TwoFactor.ResetTwoFactor;
using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;
using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;
using Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;
using Neba.Api.Security.UpdateUser;
using Neba.Api.Versioning;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

using Npgsql;

using NebaMessaging = Neba.Api.Messaging;

namespace Neba.Api.Tests.Security;

/// <summary>
/// A real host (JWT auth, permission policies, Identity on the Testcontainers Postgres, seeded roles)
/// serving the security endpoints that permission overrides and two-factor sign-in touch. Handlers are the
/// production ones, not mocks.
/// </summary>
internal sealed class SecurityApiHost
{
    private static readonly Type[] HostedTypes =
    [
        typeof(UpdateUserEndpoint),
        typeof(UpdateUserRequestValidator),
        typeof(GetUserEndpoint),
        typeof(GetUserRequestValidator),
        typeof(GetUserCountsEndpoint),
        typeof(ListUsersEndpoint),
        typeof(ListUsersRequestValidator),
        typeof(LoginEndpoint),
        typeof(LoginRequestValidator),
        typeof(RefreshTokenEndpoint),
        typeof(RefreshTokenRequestValidator),
        typeof(SignInWithTwoFactorEndpoint),
        typeof(SignInWithTwoFactorRequestValidator),
        typeof(GetTwoFactorStatusEndpoint),
        typeof(StartTwoFactorSetupEndpoint),
        typeof(StartTwoFactorSetupRequestValidator),
        typeof(ConfirmTwoFactorSetupEndpoint),
        typeof(ConfirmTwoFactorSetupRequestValidator),
        typeof(ReplaceRecoveryCodesEndpoint),
        typeof(ReplaceRecoveryCodesRequestValidator),
        typeof(VerifyTwoFactorCodeEndpoint),
        typeof(VerifyTwoFactorCodeRequestValidator),
        typeof(TurnOffTwoFactorEndpoint),
        typeof(TurnOffTwoFactorRequestValidator),
        typeof(ResetTwoFactorEndpoint),
        typeof(ResetTwoFactorRequestValidator)
    ];

    private SecurityApiHost(WebApplication app, HttpClient client)
    {
        App = app;
        Client = client;
    }

    public WebApplication App { get; }

    public HttpClient Client { get; }

    /// <summary>Starts the host on a free local port.</summary>
    /// <param name="connectionString">The fixture's database.</param>
    /// <param name="configureServices">
    /// Runs last, so it can replace the email sender and Discord notifier (strict mocks with nothing set up) or
    /// the authenticator encryptor.
    /// </param>
    /// <param name="settings">Configuration added over the defaults, such as rate limits.</param>
    public static async Task<SecurityApiHost> StartAsync(
        string connectionString,
        Action<IServiceCollection>? configureServices = null,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["JwtSettings:Issuer"] = TestAccessTokenFactory.Settings.Issuer,
            ["JwtSettings:Audience"] = TestAccessTokenFactory.Settings.Audience,
            ["JwtSettings:SigningKey"] = TestAccessTokenFactory.Settings.SigningKey,
            ["WebsiteSettings:BaseUrl"] = "https://bowlneba.com",
        });

        if (settings is not null)
        {
            builder.Configuration.AddInMemoryCollection(settings);
        }

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(connectionString).Build());
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<UpdateUserCommand, Updated>, UpdateUserCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<LoginCommand, LoginDto>, LoginCommandHandler>();

        builder.Services.AddScoped<NebaMessaging.IQueryHandler<GetUserQuery, ErrorOr<UserDetailDto>>, GetUserQueryHandler>();
        builder.Services.AddScoped<NebaMessaging.IQueryHandler<GetUserCountsQuery, UserCountsDto>, GetUserCountsQueryHandler>();
        builder.Services.AddScoped<NebaMessaging.IQueryHandler<ListUsersQuery, NebaMessaging.PagedResult<UserSummaryDto>>, ListUsersQueryHandler>();

        builder.Services.AddScoped<NebaMessaging.ICommandHandler<RefreshTokenCommand, RefreshTokenDto>, RefreshTokenCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<SignInWithTwoFactorCommand, SignInWithTwoFactorDto>, SignInWithTwoFactorCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>>, GetTwoFactorStatusQueryHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<StartTwoFactorSetupCommand, TwoFactorSetupDto>, StartTwoFactorSetupCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ConfirmTwoFactorSetupCommand, ConfirmTwoFactorSetupDto>, ConfirmTwoFactorSetupCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ReplaceRecoveryCodesCommand, ReplaceRecoveryCodesDto>, ReplaceRecoveryCodesCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<VerifyTwoFactorCodeCommand, VerifyTwoFactorCodeDto>, VerifyTwoFactorCodeCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<TurnOffTwoFactorCommand, TurnOffTwoFactorDto>, TurnOffTwoFactorCommandHandler>();
        builder.Services.AddScoped<NebaMessaging.ICommandHandler<ResetTwoFactorCommand, Deleted>, ResetTwoFactorCommandHandler>();

        // Not AddEncryption(): this host runs as Production, where a local private key is refused.
        builder.Services.AddTestAuthenticatorSecrets();
        builder.Services.AddSingleton(new Mock<IEmailSender>(MockBehavior.Strict).Object);
        builder.Services.AddSingleton(new Mock<IDiscordNotifier>(MockBehavior.Strict).Object);

        configureServices?.Invoke(builder.Services);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(UpdateUserEndpoint).Assembly];
                options.Filter = type => HostedTypes.Contains(type);
            })
            .AddVersioning();

        builder.Services.AddFusionCache();
        builder.AddSecurity();
        builder.Services.AddRateLimiting(builder.Configuration);

        var app = builder.Build();
        await app.UseSecurityInfrastructureAsync();
        app.UseRateLimiter();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
        app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await app.StartAsync();

        var address = app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        return new SecurityApiHost(app, new HttpClient { BaseAddress = new Uri(address) });
    }

    /// <summary>Stops the host. Deliberately not disposed - see DeleteArticleEndpointAuthorizationTests.</summary>
    public Task StopAsync()
    {
        Client.Dispose();
        return App.StopAsync();
    }

    public async Task<HttpResponseMessage> PutOverridesAsync(
        string accessToken,
        Ulid targetUserId,
        IReadOnlyCollection<string> added,
        IReadOnlyCollection<string> removed,
        CancellationToken ct)
    {
        // The version the website would have read just before saving.
        await using var scope = App.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var target = await new GetUserQueryHandler(dbContext).HandleAsync(new GetUserQuery { UserId = targetUserId }, ct);
        var version = target.IsError ? "no-such-user" : target.Value.Version;

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/security/users/{targetUserId}")
        {
            // UserId is a required property of the request, so the body carries it as well as the route.
            Content = JsonContent.Create(new
            {
                userId = targetUserId.ToString(),
                user = new { version, addedPermissions = added, removedPermissions = removed }
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return await Client.SendAsync(request, ct);
    }

    public async Task<IReadOnlyCollection<string>> LoginPermissionsAsync(string email, string password, CancellationToken ct)
    {
        using var response = await Client.PostAsJsonAsync("/security/login", new { email, password }, ct);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>(ct)
            ?? throw new InvalidOperationException("Login returned an empty body.");
        var accessToken = body.AccessToken
            ?? throw new InvalidOperationException("Login asked for a second step and returned no access token.");
        var token = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);

        return [.. token.Claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value)];
    }

    /// <summary>The permission values the seeded <paramref name="roleName"/> role grants, as the real seeder wrote them.</summary>
    public async Task<IReadOnlyCollection<Permissions>> SeededRolePermissionsAsync(string roleName)
    {
        await using var scope = App.Services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<ApplicationRole>>();

        var role = await roleManager.FindByNameAsync(roleName)
            ?? throw new InvalidOperationException($"Role '{roleName}' was not seeded.");
        var claims = await roleManager.GetClaimsAsync(role);

        return [.. claims.Where(c => c.Type == Permissions.ClaimType).Select(c => Permissions.FromValue(c.Value))];
    }
}