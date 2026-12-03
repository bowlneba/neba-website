using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.Components")]
public sealed class ManagementPagerTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Theory(DisplayName = "The pager should show which rows the page holds")]
    [InlineData(1, 312, "1–25 of 312", TestDisplayName = "First page")]
    [InlineData(13, 312, "301–312 of 312", TestDisplayName = "Last, partial page")]
    [InlineData(41, 1200, "1,001–1,025 of 1,200", TestDisplayName = "Thousands")]
    [InlineData(1, 0, "", TestDisplayName = "Nothing")]
    public void Render_ShouldShowRange_WhenGivenAPage(int pageNumber, int totalItems, string expected)
    {
        // Arrange
        // Act
        var cut = Render(pageNumber, totalItems);

        // Assert
        cut.Find("span").TextContent.ShouldBe(expected);
    }

    [Theory(DisplayName = "A direction with no page should be a disabled button, and the other a link")]
    [InlineData(1, 60, null, "/x?page=2", TestDisplayName = "First")]
    [InlineData(2, 60, "/x?page=1", "/x?page=3", TestDisplayName = "Middle")]
    [InlineData(3, 60, "/x?page=2", null, TestDisplayName = "Last")]
    [InlineData(1, 0, null, null, TestDisplayName = "Nothing")]
    public void Render_ShouldLinkOnlyToRealPages_WhenAtAnEnd(int pageNumber, int totalItems, string? previous, string? next)
    {
        // Arrange
        // Act
        var cut = Render(pageNumber, totalItems);

        // Assert
        var controls = cut.FindAll(".neba-btn");
        controls.Select(control => control.TextContent).ShouldBe(["Previous", "Next"]);
        controls.Select(control => control.GetAttribute("href")).ShouldBe([previous, next]);
        controls.Select(control => control.HasAttribute("disabled")).ShouldBe([previous is null, next is null]);
    }

    [Fact(DisplayName = "The pager should show the page number in place of the range when asked, under its own name")]
    public void Render_ShouldShowPageNumber_WhenAsked()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<ManagementPager>(parameters => parameters
            .Add(p => p.PageNumber, 1)
            .Add(p => p.PageSize, 25)
            .Add(p => p.TotalItems, 40)
            .Add(p => p.ShowPageNumber, true)
            .Add(p => p.AriaLabel, "Bowler pages")
            .Add(p => p.PageHref, page => "/x?page=" + page));

        // Assert
        cut.Find("span").TextContent.ShouldBe("Page 1 of 2");
        cut.Find("nav").GetAttribute("aria-label").ShouldBe("Bowler pages");
    }

    private IRenderedComponent<ManagementPager> Render(int pageNumber, int totalItems)
        => _ctx.Render<ManagementPager>(parameters => parameters
            .Add(p => p.PageNumber, pageNumber)
            .Add(p => p.PageSize, 25)
            .Add(p => p.TotalItems, totalItems)
            .Add(p => p.PageHref, page => "/x?page=" + page));
}
