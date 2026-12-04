using System.Net;

using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Cache;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.Session;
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
    private readonly FakeLogger<SystemTools> _logger = new();

    public SystemToolsTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _auth.SetAuthorized("staff@example.com");
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.bowlneba.com") });
        _ctx.Services.AddSingleton(_mockCacheApi.Object);
        _ctx.Services.AddSingleton<ILogger<SystemTools>>(_logger);

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessor.Object);

        // Non-Production by default, as in local dev, where the shared auth cookie has no Domain (see SystemTools).
        SetEnvironment("Development");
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

    private void SeedToken()
        => _ctx.Services.GetRequiredService<SessionTokenCache>()
            .Set(new SessionTokens("test-user", "test-user@bowlneba.com", "test-token", "test-refresh"));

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
    public void LocalDashboardBase_ShouldUseWebsiteHost_WhenBothAreLocal(string api, string website, string expected)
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

    [Fact(DisplayName = "A refused clear should show a failure toast with the status code")]
    public void ClearCache_ShouldShowStatusCode_WhenApiRefuses()
    {
        // Arrange
        SetupClearCache(HttpStatusCode.Forbidden);
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Severity.ShouldBe(NotifySeverity.Error);
        _toastService.Current.Message.ShouldContain("403");
    }

    [Fact(DisplayName = "A clear that throws should be logged and shown")]
    public void ClearCache_ShouldLogAndShowMessage_WhenApiThrows()
    {
        // Arrange
        var failure = new HttpRequestException("Connection refused");
        _mockCacheApi.Setup(api => api.ClearCacheAsync(It.IsAny<CancellationToken>())).ThrowsAsync(failure);
        var cut = RenderConfirming();

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        _toastService.Current.ShouldNotBeNull();
        _toastService.Current.Message.ShouldBe("Connection refused");
        _logger.LatestRecord.Exception.ShouldBe(failure);
    }
}
