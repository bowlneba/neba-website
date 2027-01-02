using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.Cache;
using Neba.TestFactory.Attributes;
using Neba.Website.Server;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Management;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests;

[UnitTest]
[Component("Website.Routes")]
public sealed class RoutesTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly ToastService _toastService = new();

    public RoutesTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.AddAuthorization().SetNotAuthorized();

        // A refused page keeps its own layout, so the portal frame renders around the message.
        _ctx.Services.AddSingleton(new ManagementModuleCatalog([]));
        _ctx.Services.AddScoped<SessionTokenCache>();
        _ctx.Services.AddSingleton(TimeProvider.System);
        _ctx.Services.AddHttpClient();
        _ctx.Services.AddSingleton(_toastService);
        _ctx.Services.AddSingleton(new NebaApiConfiguration { BaseUrl = new Uri("https://api.bowlneba.com") });
        _ctx.Services.AddSingleton(new Mock<ICacheApi>(MockBehavior.Strict).Object);

        var httpContextAccessor = new Mock<IHttpContextAccessor>(MockBehavior.Strict);
        httpContextAccessor.SetupGet(accessor => accessor.HttpContext).Returns((HttpContext?)null);
        _ctx.Services.AddSingleton(httpContextAccessor.Object);

        var environment = new Mock<IWebHostEnvironment>(MockBehavior.Strict);
        environment.Setup(host => host.EnvironmentName).Returns("Production");
        _ctx.Services.AddSingleton(environment.Object);

        _ctx.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _toastService.Dispose();
    }

    [Fact(DisplayName = "Should show the no-access message in place of a page the router refuses")]
    public void Render_ShouldShowNoAccessMessage_WhenRouterRefusesPage()
    {
        // Arrange
        _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(ManagementPortal.HomeRoute);

        // Act
        var cut = _ctx.Render<Routes>();

        // Assert
        cut.WaitForAssertion(() => cut.FindAll(".no-access").Count.ShouldBe(1));
    }
}