using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Pages;

namespace Neba.Website.Tests.Pages;

[UnitTest]
[Component("Website.Pages.NotFound")]
public sealed class NotFoundTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should say the page was not found, under a gutter ball that screen readers skip")]
    public void Render_ShouldShowNotFound_WhenRendered()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<NotFound>();

        // Assert
        cut.Find("h1").TextContent.Trim().ShouldBe("Page Not Found");
        cut.Markup.ShouldContain("404");
        cut.FindAll("svg.gutter-ball[aria-hidden=true]").Count.ShouldBe(1);
        cut.Find("a.neba-btn-primary").GetAttribute("href").ShouldBe("/");
    }
}