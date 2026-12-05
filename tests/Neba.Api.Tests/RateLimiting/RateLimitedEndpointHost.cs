using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Neba.Api.RateLimiting;
using Neba.Api.Versioning;

namespace Neba.Api.Tests.RateLimiting;

/// <summary>
/// A real FastEndpoints host serving one production endpoint, with its production groups and the production
/// <c>AddRateLimiting()</c>. Which of the group's and the endpoint's policies wins is decided by how
/// FastEndpoints orders conventions, which a minimal-API <c>MapGroup</c> does not reproduce.
/// </summary>
internal sealed class RateLimitedEndpointHost
{
    /// <summary>The configured limit of the policy under test. The public limit is far higher.</summary>
    public const int PermitLimit = 2;

    private const string PublicPermitLimit = "100";
    private const string WindowSeconds = "600";

    private RateLimitedEndpointHost(WebApplication app, HttpClient client)
    {
        App = app;
        Client = client;
    }

    public WebApplication App { get; }

    public HttpClient Client { get; }

    /// <summary>Starts the host on a free local port.</summary>
    /// <param name="policySettingPrefix">The settings prefix of the policy under test, such as <c>BowlerSearch</c>, or <c>null</c> for the defaults.</param>
    /// <param name="configureServices">Registers the endpoint's handler.</param>
    /// <param name="endpointTypes">The endpoint and its validator.</param>
    public static async Task<RateLimitedEndpointHost> StartAsync(
        string? policySettingPrefix,
        Action<IServiceCollection> configureServices,
        params Type[] endpointTypes)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AllowedHosts"] = "*",
            ["RateLimiting:PermitLimit"] = PublicPermitLimit,
            ["RateLimiting:WindowSeconds"] = WindowSeconds,
        });

        // With no prefix the policy under test keeps its default limits.
        if (policySettingPrefix is not null)
        {
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"RateLimiting:{policySettingPrefix}PermitLimit"] = $"{PermitLimit}",
                [$"RateLimiting:{policySettingPrefix}WindowSeconds"] = WindowSeconds,
            });
        }

        configureServices(builder.Services);

        builder.Services
            .AddFastEndpoints(options =>
            {
                options.Assemblies = [typeof(RateLimitingConfiguration).Assembly];
                options.Filter = type => endpointTypes.Contains(type);
            })
            .AddVersioning();

        builder.Services.AddRateLimiting(builder.Configuration);

        var app = builder.Build();
        app.UseRateLimiter();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
        app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        await app.StartAsync();

        var address = app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

        return new RateLimitedEndpointHost(app, new HttpClient { BaseAddress = new Uri(address) });
    }

    /// <summary>Stops the host. Deliberately not disposed - see DeleteArticleEndpointAuthorizationTests.</summary>
    public Task StopAsync()
    {
        Client.Dispose();
        return App.StopAsync();
    }
}