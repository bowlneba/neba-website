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
using Neba.Api.Contracts.Security.Authorization;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account;
using Neba.Website.Server.Management;
using Neba.Website.Server.Management.Users;

namespace Neba.Website.Tests.Management;

/// <summary>
/// The portal's middleware in the order <c>Program.cs</c> uses, with stub pages in place of the real ones. The Playwright
/// suite covers <c>Program.cs</c> itself.
/// </summary>
[IntegrationTest]
[Component("Website.Management.Pipeline")]
public sealed class ManagementPortalPipelineTests : IAsyncLifetime
{
    private readonly FakeLogCollector _logs = new();
    private readonly SocketsHttpHandler _handler = new() { AllowAutoRedirect = false };
    private readonly FakeLoggerProvider _loggerProvider;
#pragma warning disable CA2213 // Stopped, never disposed: see docs/learnings/testing.md.
    private WebApplication _app = null!;
#pragma warning restore CA2213
    private HttpClient _client = null!;

    public ManagementPortalPipelineTests() => _loggerProvider = new FakeLoggerProvider(_logs);

    public async ValueTask InitializeAsync()
    {
        // An empty builder reads no settings files. This project builds against the website and the API, and either one's
        // appsettings can end up in its output folder; the API's Development file refuses every host but localhost.
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders().AddProvider(_loggerProvider);
        builder.Services.AddRoutingCore();
        builder.Services.AddAccountServices(new ConfigurationBuilder().Build(), builder.Environment);
        builder.Services.AddManagementPortal();

        _app = builder.Build();
        _app.UseManagementPortalStatusPages();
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
        _app.MapGet("/public", () => "public page");
        _app.MapGet("/public-refused", () => "never shown").RequireAuthorization(ManagementPortal.RefuseAllPolicy);
        _app.MapGet(ManagementPortal.NoAccessRoute, () => "no-access page").RequireAuthorization();
        _app.MapGet(ManagementPortal.HomeRoute, () => "home page").RequireAuthorization(ManagementPortal.AccessPolicy);
        _app.MapManagementPortalFallback();
        _app.MapOldUserAddresses();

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

    [Theory(DisplayName = "An old user address should send the person to the portal page")]
    [InlineData("/account/users", "/management/users", TestDisplayName = "The list")]
    [InlineData("/account/users?page=3", "/management/users?page=3", TestDisplayName = "A page of the list")]
    [InlineData("/account/create-user", "/management/users/new", TestDisplayName = "Create")]
    [InlineData("/account/users/abc123/edit", "/management/users/abc123/edit", TestDisplayName = "Edit")]
    public async Task OldUserAddress_ShouldRedirect_WhenRequested(string oldAddress, string expected)
    {
        // Arrange
        // Act
        using var response = await GetAsync(oldAddress);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe(expected);
    }

    [Theory(DisplayName = "A signed-out person should go to login, with the address to return to")]
    [InlineData("/management", "%2Fmanagement", TestDisplayName = "Signed out at Home")]
    [InlineData("/management/nothing", "%2Fmanagement%2Fnothing", TestDisplayName = "Signed out at an unknown address")]
    public async Task Get_ShouldGoToLogin_WhenSignedOut(string path, string encodedPath)
    {
        // Arrange
        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location!.PathAndQuery.ShouldBe($"/account/login?ReturnUrl={encodedPath}");
    }

    [Theory(DisplayName = "A forbidden address and an unknown one should give the same 403 page")]
    [InlineData("/management", TestDisplayName = "Home")]
    [InlineData("/Management", TestDisplayName = "Home in another letter case")]
    [InlineData("/management/nothing", TestDisplayName = "An unknown address")]
    [InlineData("/management/nothing/deeper.css", TestDisplayName = "An unknown file address")]
    public async Task Get_ShouldShowNoAccessPage_WhenPersonHasNoModule(string path)
    {
        // Arrange
        await SignInAsync("News.CreateArticle");

        // Act
        using var response = await GetAsync(path);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await BodyAsync(response)).ShouldBe("no-access page");
    }

    [Fact(DisplayName = "Home should open for a person with one module")]
    public async Task Get_ShouldOpenHome_WhenPersonHasOneModule()
    {
        // Arrange
        await SignInAsync("Bowlers.ViewAddresses");

        // Act
        using var response = await GetAsync("/management");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BodyAsync(response)).ShouldBe("home page");
    }

    [Theory(DisplayName = "Every portal response should stay out of caches and search engines, redirects and refusals included")]
    [InlineData("/management", null, TestDisplayName = "A login redirect")]
    [InlineData("/management", "Bowlers.ViewAddresses", TestDisplayName = "An opened page")]
    [InlineData("/management", "News.CreateArticle", TestDisplayName = "A refused page")]
    [InlineData("/management/nothing", "Bowlers.ViewAddresses", TestDisplayName = "A refused unknown address")]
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
    [InlineData("/public", HttpStatusCode.OK, "public page", TestDisplayName = "A public page")]
    [InlineData("/nothing", HttpStatusCode.NotFound, "public not-found page", TestDisplayName = "An unknown public address")]
    [InlineData("/management-team", HttpStatusCode.NotFound, "public not-found page", TestDisplayName = "A public address that starts like the portal")]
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

    [Fact(DisplayName = "A refusal outside the portal should still go to the site's access-denied address")]
    public async Task Get_ShouldRedirectToAccessDenied_WhenRefusedOutsidePortal()
    {
        // Arrange
        await SignInAsync("News.CreateArticle");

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
        await SignInAsync("News.CreateArticle");
        _logs.Clear();

        // Act
        using var response = await GetAsync("/management/nothing?name=Pell");

        // Assert
        var record = _logs.GetSnapshot()
            .Where(entry => entry.Category == typeof(ManagementModuleCatalog).FullName)
            .ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("The Management Portal refused user user-1 at /management/nothing");
        record.StructuredState!.ShouldNotContain(pair => pair.Value != null
            && (pair.Value.Contains("staff@", StringComparison.Ordinal) || pair.Value.Contains("Pell", StringComparison.Ordinal)));
    }
}