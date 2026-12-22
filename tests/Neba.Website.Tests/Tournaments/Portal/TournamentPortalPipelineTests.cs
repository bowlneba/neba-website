using System.Net;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account;
using Neba.Website.Server.Management;
using Neba.Website.Server.Tournaments.Portal;

namespace Neba.Website.Tests.Tournaments.Portal;

/// <summary>
/// Both portals' middleware in the order <c>Program.cs</c> uses, with stub pages in place of the real ones. The Playwright
/// suite covers <c>Program.cs</c> itself.
/// </summary>
[IntegrationTest]
[Component("Website.Tournaments.Portal.Pipeline")]
public sealed class TournamentPortalPipelineTests : IAsyncLifetime
{
    private const string AreaPermission = "Tournaments.ManageTournamentStatus";
    private const string OtherPermission = "News.CreateArticle";

    private readonly FakeLogCollector _logs = new();
    private readonly SocketsHttpHandler _handler = new() { AllowAutoRedirect = false };
    private readonly FakeLoggerProvider _loggerProvider;
#pragma warning disable CA2213 // Stopped, never disposed: see docs/learnings/testing.md.
    private WebApplication _app = null!;
#pragma warning restore CA2213
    private HttpClient _client = null!;

    public TournamentPortalPipelineTests() => _loggerProvider = new FakeLoggerProvider(_logs);

    public async ValueTask InitializeAsync()
    {
        // An empty builder reads no settings files: see ManagementPortalPipelineTests.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders().AddProvider(_loggerProvider);
        builder.Services.AddRoutingCore();
        builder.Services.AddAccountServices(new ConfigurationBuilder().Build(), builder.Environment);
        builder.Services.AddManagementPortal();
        builder.Services.AddTournamentPortal();

        _app = builder.Build();
        _app.UseManagementPortalStatusPages();
        _app.UseTournamentPortalStatusPages();
        _app.UseRouting();
        _app.UseAuthentication();
        _app.UseAuthorization();

        _app.MapGet("/sign-in", async (HttpContext context, string permission) =>
            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, "user-1"),
                        new Claim(ClaimTypes.Email, "staff@example.com"),
                        new Claim(Permissions.ClaimType, permission),
                    ],
                    CookieAuthenticationDefaults.AuthenticationScheme))));
        _app.MapGet("/not-found", () => "public not-found page");
        _app.MapGet("/tournaments/{id}", (string id) => "public tournament page");
        _app.MapGet("/public-refused", () => "never shown").RequireAuthorization(TournamentPortal.RefuseAllPolicy);
        _app.MapGet(ManagementPortal.NoAccessRoute, () => "management no-access page").RequireAuthorization();
        _app.MapManagementPortalFallback();
        _app.MapGet(TournamentPortal.NoAccessRoute, () => "tournament no-access page").RequireAuthorization();
        _app.MapGet(TournamentPortal.HomeRoute, () => "overview").RequireAuthorization(TournamentPortal.AccessPolicy);
        _app.MapTournamentPortalFallback();

        await _app.StartAsync(TestContext.Current.CancellationToken);

        _client = new HttpClient(_handler) { BaseAddress = new Uri(_app.Urls.Single()) };
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        _handler.Dispose();
        await _app.StopAsync(CancellationToken.None);
        _loggerProvider.Dispose();
    }

    private Task<HttpResponseMessage> GetAsync(string path)
        => _client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

    private async Task SignInAsync(string permission)
    {
        using var response = await GetAsync($"/sign-in?permission={permission}");
        response.EnsureSuccessStatusCode();
    }

    private static Task<string> BodyAsync(HttpResponseMessage response)
        => response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    [Fact(DisplayName = "A signed-out person should go to login, with the address to return to")]
    public async Task Get_ShouldGoToLogin_WhenSignedOut()
    {
        // Arrange
        // Act
        using var response = await GetAsync("/tournaments/abc/portal/fines");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location!.PathAndQuery.ShouldBe("/account/login?ReturnUrl=%2Ftournaments%2Fabc%2Fportal%2Ffines");
    }

    [Theory(DisplayName = "Each portal should show its own no-access page for a refused address")]
    [InlineData("/tournaments/abc/portal", OtherPermission, "tournament no-access page", TestDisplayName = "The overview, with no area")]
    [InlineData("/Tournaments/abc/Portal", OtherPermission, "tournament no-access page", TestDisplayName = "Another letter case")]
    [InlineData("/tournaments/abc/portal/nothing", AreaPermission, "tournament no-access page", TestDisplayName = "An unknown address, with an area")]
    [InlineData("/tournaments/abc/portal/nothing/deeper.css", AreaPermission, "tournament no-access page", TestDisplayName = "An unknown file address")]
    [InlineData("/management/nothing", AreaPermission, "management no-access page", TestDisplayName = "A Management address")]
    public async Task Get_ShouldShowOwnNoAccessPage_WhenRefused(string path, string permission, string body)
    {
        // Arrange
        await SignInAsync(permission);

        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await BodyAsync(response)).ShouldBe(body);
    }

    [Fact(DisplayName = "The overview should open for a person with one area")]
    public async Task Get_ShouldOpenOverview_WhenPersonHasOneArea()
    {
        // Arrange
        await SignInAsync(AreaPermission);

        // Act
        using var response = await GetAsync("/tournaments/abc/portal");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(response)).ShouldBe("overview");
    }

    [Theory(DisplayName = "Every portal response should stay out of caches and search engines, redirects and refusals included")]
    [InlineData("/tournaments/abc/portal", null, TestDisplayName = "A login redirect")]
    [InlineData("/tournaments/abc/portal", AreaPermission, TestDisplayName = "An opened page")]
    [InlineData("/tournaments/abc/portal", OtherPermission, TestDisplayName = "A refused page")]
    public async Task Get_ShouldSetPortalHeaders_WhenAddressIsInPortal(string path, string? permission)
    {
        // Arrange
        if (permission is not null)
        {
            await SignInAsync(permission);
        }

        // Act
        using var response = await GetAsync(path);

        // Assert
        response.Headers.CacheControl!.ToString().ShouldBe("no-store");
        response.Headers.GetValues("X-Robots-Tag").ShouldBe(["noindex, nofollow"]);
    }

    [Theory(DisplayName = "Public addresses should keep their own pages and headers")]
    [InlineData("/tournaments/abc", HttpStatusCode.OK, "public tournament page", TestDisplayName = "The tournament's public page")]
    [InlineData("/tournaments/abc/portal-x", HttpStatusCode.NotFound, "public not-found page", TestDisplayName = "An address that starts like the portal")]
    public async Task Get_ShouldLeaveAddressAlone_WhenOutsidePortal(string path, HttpStatusCode status, string body)
    {
        // Arrange
        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(status);
        (await BodyAsync(response)).ShouldBe(body);
        response.Headers.Contains("X-Robots-Tag").ShouldBeFalse();
    }

    [Fact(DisplayName = "A refusal outside both portals should still go to the site's access-denied address")]
    public async Task Get_ShouldRedirectToAccessDenied_WhenRefusedOutsidePortals()
    {
        // Arrange
        await SignInAsync(OtherPermission);

        // Act
        using var response = await GetAsync("/public-refused");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location!.AbsolutePath.ShouldBe("/account/access-denied");
    }

    [Fact(DisplayName = "A refusal should log the user ID and the path, and neither the email nor the query string")]
    public async Task Get_ShouldLogRefusal_WhenPersonIsRefused()
    {
        // Arrange
        await SignInAsync(OtherPermission);
        _logs.Clear();

        // Act
        using var response = await GetAsync("/tournaments/abc/portal/fines?name=Pell");

        // Assert
        var record = _logs.GetSnapshot()
            .Where(entry => entry.Category == typeof(TournamentAreaCatalog).FullName)
            .ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("The Tournament Portal refused user user-1 at /tournaments/abc/portal/fines");
        record.StructuredState!.ShouldNotContain(pair => pair.Value != null
            && (pair.Value.Contains("staff@", StringComparison.Ordinal) || pair.Value.Contains("Pell", StringComparison.Ordinal)));
    }
}