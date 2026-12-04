using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Cache;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Clock;
using Neba.Website.Server.Management.Tools;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

using Refit.Testing;

namespace Neba.Website.Tests.Management.Tools;

[UnitTest]
[Component("Website.Management.Tools.SystemTools")]
public sealed class SystemToolsTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;
    private readonly Mock<ICacheApi> _mockCacheApi = new(MockBehavior.Strict);
    private readonly ToastService _toastService = new();
    private readonly FakeLogger<ApiExecutor> _logger = new();

    public SystemToolsTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(_mockCacheApi.Object);

        var stopwatch = new Mock<IStopwatchProvider>(MockBehavior.Strict);
        stopwatch.Setup(x => x.GetTimestamp()).Returns(0L);
        stopwatch.Setup(x => x.GetElapsedTime(It.IsAny<long>())).Returns(TimeSpan.Zero);
        _ctx.Services.AddSingleton(sp => new ApiExecutor(stopwatch.Object, sp.GetRequiredService<NavigationManager>(), _logger));

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessor.Object);

        // Non-Production by default, as in local dev, where the shared auth cookie has no Domain (see SystemTools).
        SetEnvironment("Development");
        SetApi();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private void SetEnvironment(string environmentName)
    {
        var environment = new Mock<IWebHostEnvironment>(MockBehavior.Strict);
        environment.Setup(host => host.EnvironmentName).Returns(environmentName);
        _ctx.Services.AddSingleton(environment.Object);
    }

    private void SetApi(string baseUrl = "https://api.bowlneba.com", string? browserBaseUrl = null)
    {
        _ctx.Services.AddSingleton(new NebaApiConfiguration
        {
            BaseUrl = new Uri(baseUrl),
            BrowserBaseUrl = browserBaseUrl is null ? null : new Uri(browserBaseUrl)
        });
    }

    private void SeedToken(string accessToken = "test-token")
        => _ctx.Services.GetRequiredService<SessionTokenCache>()
            .Set(new SessionTokens("test-user", "test-user@bowlneba.com", accessToken, "test-refresh"));

    private IRenderedComponent<SystemTools> Render(params Permissions[] permissions)
    {
        _auth.SetPolicies([.. permissions.Select(permission => permission.PolicyName)]);

        return _ctx.Render<SystemTools>();
    }

    private IRenderedComponent<SystemTools> RenderConfirming()
    {
        var cut = Render(Permissions.ClearCache);
        cut.Find("button.side-link").Click();

        return cut;
    }

    private void SetupClearCache(HttpStatusCode status)
    {
        using var response = new StubApiResponse<object>
        {
            IsSuccessStatusCode = status == HttpStatusCode.OK,
            StatusCode = status,
        };

        _mockCacheApi.Setup(api => api.ClearCacheAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);
    }

    [Fact(DisplayName = "Should show nothing to someone with neither tool's permission")]
    public void Render_ShouldShowNothing_WhenPersonHasNoToolPermission()
    {
        // Arrange
        SeedToken();

        // Act
        var cut = Render(Permissions.GetUsers);

        // Assert
        cut.FindAll(".side-link").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should link to the dashboard in a new tab, with the access token outside production")]
    public void Render_ShouldLinkWithToken_WhenNotProduction()
    {
        // Arrange
        SeedToken();

        // Act
        var cut = Render(Permissions.ViewBackgroundJobsDashboard);

        // Assert
        var link = cut.Find("a.side-link");
        link.GetAttribute("href").ShouldBe("https://api.bowlneba.com/background-jobs?access_token=test-token");
        link.GetAttribute("target").ShouldBe("_blank");
        cut.FindAll("button.side-link").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should show no dashboard link outside production when there is no access token")]
    public void Render_ShouldShowNoLink_WhenNoTokenOutsideProduction()
    {
        // Arrange
        // Act
        var cut = Render(Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.FindAll("a.side-link").ShouldBeEmpty();
    }

    [Theory(DisplayName = "In production the dashboard link should never carry the access token")]
    [InlineData(true, TestDisplayName = "With a token cached")]
    [InlineData(false, TestDisplayName = "With no token")]
    public void Render_ShouldLinkWithoutToken_WhenProduction(bool hasToken)
    {
        // Arrange
        SetEnvironment("Production");

        if (hasToken)
        {
            SeedToken();
        }

        // Act
        var cut = Render(Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.Find("a.side-link").GetAttribute("href").ShouldBe("https://api.bowlneba.com/background-jobs");
    }

    [Theory(DisplayName = "A local dashboard address should take the website's host, so the sign-in cookie goes with it")]
    [InlineData("http://localhost:5100/", "http://web-bowlneba.dev.localhost:5200/", "http://web-bowlneba.dev.localhost:5100/", TestDisplayName = "Website on a dev.localhost name")]
    [InlineData("http://localhost:5100/", "http://localhost:5200/", "http://localhost:5100/", TestDisplayName = "Website on localhost")]
    [InlineData("https://api.bowlneba.com/", "http://localhost:5200/", "https://api.bowlneba.com/", TestDisplayName = "A remote API")]
    [InlineData("http://localhost:5100/", "https://bowlneba.com/", "http://localhost:5100/", TestDisplayName = "A remote website")]
    [InlineData("http://localhost:5100/", "https://notlocalhost/", "http://localhost:5100/", TestDisplayName = "A name that only ends in the same letters")]
    public void LocalDashboardBase_ShouldReturnExpectedAddress_WhenGivenApiAndWebsite(string api, string website, string expected)
    {
        // Arrange
        // Act
        var address = SystemTools.LocalDashboardBase(new Uri(api), new Uri(website));

        // Assert
        address.ShouldBe(new Uri(expected));
    }

    [Fact(DisplayName = "Clear Cache should ask first, and clear nothing yet")]
    public void ClearCache_ShouldAskFirst_WhenClicked()
    {
        // Arrange
        // Act
        var cut = RenderConfirming();

        // Assert
        cut.Find("button.confirm-action-modal-confirm").TextContent.Trim().ShouldBe("Clear Cache");
        _mockCacheApi.Verify(api => api.ClearCacheAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Cancelling should close the question and clear nothing")]
    public void ClearCache_ShouldClearNothing_WhenCancelled()
    {
        // Arrange
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Assert
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
        _mockCacheApi.Verify(api => api.ClearCacheAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "Confirming should clear the cache, say so and close the question")]
    public void ClearCache_ShouldShowSuccessToast_WhenConfirmed()
    {
        // Arrange
        SetupClearCache(HttpStatusCode.OK);
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Success);
        _toastService.Current.Title.ShouldBe("Cache Cleared");
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A refused clear should show a failure toast and close the question")]
    public void ClearCache_ShouldShowFailure_WhenApiRefuses()
    {
        // Arrange
        SetupClearCache(HttpStatusCode.Forbidden);
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
        _toastService.Current.Title.ShouldBe("Cache Clear Failed");
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A clear that throws should be logged, shown and close the question")]
    public void ClearCache_ShouldLogAndShowFailure_WhenApiThrows()
    {
        // Arrange
        var failure = new HttpRequestException("Connection refused");
        _mockCacheApi.Setup(api => api.ClearCacheAsync(It.IsAny<CancellationToken>())).ThrowsAsync(failure);
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
        _toastService.Current.Title.ShouldBe("Cache Clear Failed");
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Error);
        _logger.LatestRecord.Exception.ShouldBe(failure);
        cut.FindAll("button.confirm-action-modal-confirm").ShouldBeEmpty();
    }

    [Fact(DisplayName = "While the cache clears, the question should stay and its buttons be disabled")]
    public void ClearCache_ShouldShowBusy_WhileClearing()
    {
        // Arrange
        _mockCacheApi
            .Setup(api => api.ClearCacheAsync(It.IsAny<CancellationToken>()))
            .Returns(new TaskCompletionSource<Refit.IApiResponse>().Task);
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        var confirm = cut.Find("button.confirm-action-modal-confirm");
        confirm.TextContent.ShouldContain("Clearing...");
        confirm.HasAttribute("disabled").ShouldBeTrue();
        cut.Find("button.confirm-action-modal-cancel").HasAttribute("disabled").ShouldBeTrue();
    }

#pragma warning disable CA1054 // InlineData cannot pass a Uri.
    [Theory(DisplayName = "A local dashboard link should use the host the website is browsed on")]
    [InlineData("http://localhost:5100", null, "http://web.dev.localhost:5100/background-jobs?access_token=test-token", TestDisplayName = "From the API address")]
    [InlineData("http://neba-api:8080", "http://localhost:5199", "http://web.dev.localhost:5199/background-jobs?access_token=test-token", TestDisplayName = "From the browser's API address")]
    public void Render_ShouldRewriteHost_WhenBothAreLocal(string baseUrl, string? browserBaseUrl, string expected)
    {
        // Arrange
        SetApi(baseUrl, browserBaseUrl);
        _ctx.Services.AddSingleton<NavigationManager>(new FixedNavigationManager("http://web.dev.localhost:5200/"));
        SeedToken();

        // Act
        var cut = Render(Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.Find("a.side-link").GetAttribute("href").ShouldBe(expected);
    }

#pragma warning restore CA1054

    [Fact(DisplayName = "The token in the dashboard link should be escaped")]
    public void Render_ShouldEscapeToken_WhenNotProduction()
    {
        // Arrange
        SeedToken("a+b&c=d");

        // Act
        var cut = Render(Permissions.ViewBackgroundJobsDashboard);

        // Assert
        cut.Find("a.side-link").GetAttribute("href").ShouldEndWith("?access_token=a%2Bb%26c%3Dd");
    }

    private sealed class FixedNavigationManager : NavigationManager
    {
        public FixedNavigationManager(string baseUri) => Initialize(baseUri, baseUri);
    }
}
