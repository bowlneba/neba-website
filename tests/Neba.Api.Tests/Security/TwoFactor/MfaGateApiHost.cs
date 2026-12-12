using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.TestFactory.Infrastructure;

using Npgsql;

namespace Neba.Api.Tests.Security.TwoFactor;

/// <summary>
/// A real host (the production <c>AddSecurity()</c> authentication and policies) serving
/// <see cref="MfaGatedEndpoint"/> and a stand-in for the dashboard path. Its connection string leads nowhere,
/// so a request that read the database would fail: the stored session comes from <see cref="Sessions"/>.
/// </summary>
internal sealed class MfaGateApiHost
{
    public const string DashboardPath = "/background-jobs";

    private const string DeadConnectionString = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1";

    private MfaGateApiHost(WebApplication app, HttpClient client, StubStoredSessionReader sessions)
    {
        App = app;
        Client = client;
        Sessions = sessions;
    }

    /// <summary>The stored session record the gate reads in place of the database.</summary>
    public StubStoredSessionReader Sessions { get; }

    public WebApplication App { get; }

    public HttpClient Client { get; }

    public static async Task<MfaGateApiHost> StartAsync(TimeProvider? timeProvider = null)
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
            ["AllowedHosts"] = "*",
        });

        builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(DeadConnectionString).Build());

        builder.Services.AddFastEndpoints(options =>
        {
            options.Assemblies = [typeof(MfaGatedEndpoint).Assembly];
            options.Filter = type => type == typeof(MfaGatedEndpoint);
        });

        // The gate asks the clock how old a code is, so a test sets it.
        builder.Services.RemoveAll<TimeProvider>();
        builder.Services.AddSingleton(timeProvider ?? TimeProvider.System);

        builder.AddSecurity();

        var sessions = new StubStoredSessionReader();
        builder.Services.RemoveAll<IStoredSessionReader>();
        builder.Services.AddSingleton<IStoredSessionReader>(sessions);

        // Cookies made here are read here, and no key ring is written to disk.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

        var app = builder.Build();

        // Not UseSecurityInfrastructureAsync(): it seeds roles, which needs the database.
        app.UseAuthentication();
        app.UseAuthorization();

        // See DeleteArticleEndpointAuthorizationTests for why UsePropertyNamingPolicy is disabled here.
        app.UseFastEndpoints(c => c.Validation.UsePropertyNamingPolicy = false);

        app.MapGet(DashboardPath, () => Results.NoContent()).RequireAuthorization();

        await app.StartAsync();

        var address = app.Services
            .GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!
            .Addresses
            .First();

#pragma warning disable CA2000 // The client owns the handler and disposes it.
        var client = new HttpClient(new HttpClientHandler { UseCookies = false, CheckCertificateRevocationList = true }) { BaseAddress = new Uri(address) };
#pragma warning restore CA2000

        return new MfaGateApiHost(app, client, sessions);
    }

    /// <summary>A <c>Cookie</c> header value holding a website sign-in this host accepts.</summary>
    public string CreateWebsiteCookie(params IEnumerable<Claim> claims)
    {
        var options = App.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        var ticket = new AuthenticationTicket(principal, CookieAuthenticationDefaults.AuthenticationScheme);

        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}";
    }

    /// <summary>Stops the host. Deliberately not disposed - see DeleteArticleEndpointAuthorizationTests.</summary>
    public Task StopAsync()
    {
        Client.Dispose();
        return App.StopAsync();
    }
}

/// <summary>Answers the gate with one record for every user, or none.</summary>
internal sealed class StubStoredSessionReader : IStoredSessionReader
{
    public StoredRefreshToken? Record { get; set; }

    public Task<StoredRefreshToken?> ReadAsync(Ulid userId, CancellationToken cancellationToken)
        => Task.FromResult(Record);
}
