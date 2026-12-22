using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;

using Neba.TestFactory.Attributes;
using Neba.Website.Server;

namespace Neba.Website.Tests;

[UnitTest]
[Component("Website.App")]
public sealed class AppTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public AppTests()
    {
        // The document's shell is under test, not what these draw.
        _ctx.ComponentFactories.AddStub<Routes>();
        _ctx.ComponentFactories.AddStub<HeadOutlet>();
        _ctx.ComponentFactories.AddStub<ImportMap>();
    }

    public void Dispose() => _ctx.Dispose();

    [Theory(DisplayName = "Only portal pages should ask search engines to stay away")]
    [InlineData("/management", true, TestDisplayName = "The Management Portal")]
    [InlineData("/tournaments/abc/portal", true, TestDisplayName = "The Tournament Portal")]
    [InlineData("/tournaments/abc", false, TestDisplayName = "A public page")]
    public void Render_ShouldSetRobotsTag_ForPortalPagesOnly(string path, bool isHidden)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        // Act
        var cut = _ctx.Render<App>(parameters => parameters.AddCascadingValue<HttpContext>(context));

        // Assert
        cut.FindAll("meta[name='robots']").Count.ShouldBe(isHidden ? 1 : 0);
    }
}
