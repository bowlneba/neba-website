using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Cache;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Layout;
using Neba.Website.Server.Management;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Layout;

[UnitTest]
[Component("Website.Layout.ManagementLayout")]
public sealed class ManagementLayoutTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly ToastService _toastService = new();

    public ManagementLayoutTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetAuthorized("staff@example.com");
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([]));
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.bowlneba.com") });
        _ctx.Services.AddSingleton(new Mock<ICacheApi>(MockBehavior.Strict).Object);

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessor.Object);

        var environment = new Mock<IWebHostEnvironment>(MockBehavior.Strict);
        environment.Setup(host => host.EnvironmentName).Returns("Production");
        _ctx.Services.AddSingleton(environment.Object);
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    private IRenderedComponent<ManagementLayout> Render()
    {
        // ToastHost reads it.
        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return _ctx.Render<ManagementLayout>(parameters => parameters.Add(layout => layout.Body, "<h1>Addresses</h1>"));
    }

    [Fact(DisplayName = "Should show the page between the bar and the footer, and no public navigation")]
    public void Render_ShouldShowFrame_WhenPageHasContent()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.Find("main#main-content h1").TextContent.ShouldBe("Addresses");
        cut.Find("footer").TextContent.ShouldBe($"v{WebsiteVersion.Current}");
        cut.FindAll(".neba-navbar").ShouldBeEmpty();
        cut.FindAll(".neba-top-banner").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should host toasts, as the public layout does")]
    public void Render_ShouldHostToasts_WhenInPortal()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.FindComponents<ToastHost>().Count.ShouldBe(1);
    }

    [Fact(DisplayName = "Back to BowlNEBA should leave with a full page load")]
    public void Render_ShouldLinkBackToPublicSite_WhenInPortal()
    {
        // Arrange
        // Act
        var link = Render().Find("a.portal-back");

        // Assert
        link.GetAttribute("href").ShouldBe("/");
        link.GetAttribute("data-enhance-nav").ShouldBe("false");
    }

    [Fact(DisplayName = "Should mark the parts that management-drawer.js looks for")]
    public void Render_ShouldMarkDrawerParts_WhenInPortal()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.FindAll("[data-management-portal]").Count.ShouldBe(1);
        cut.FindAll("[data-management-menu-close]").Count.ShouldBe(2);
        cut.FindAll("[data-management-menu] button[data-management-menu-close][aria-label='Close menu']").Count.ShouldBe(1);
        cut.FindAll("[data-management-behind]").Count.ShouldBe(4);
        cut.FindAll("[data-management-portal] a.skip-link[data-management-behind]").Count.ShouldBe(1);
        var menu = cut.Find("[data-management-menu]");
        var button = cut.Find("button[data-management-menu-open]");
        button.GetAttribute("aria-controls").ShouldBe(menu.Id);
        button.GetAttribute("aria-expanded").ShouldBe("false");
        menu.Closest("[data-management-behind]").ShouldBeNull();
    }

    [Fact(DisplayName = "Should start with a skip link to the main content")]
    public void Render_ShouldStartWithSkipLink_WhenInPortal()
    {
        // Arrange
        // Act
        var cut = Render();

        // Assert
        cut.Find("a").GetAttribute("href").ShouldBe("#main-content");
    }
}