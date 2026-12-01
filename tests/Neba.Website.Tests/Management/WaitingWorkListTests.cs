using Bunit;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.WaitingWorkList")]
public sealed class WaitingWorkListTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<WaitingWorkList> Render(params WaitingWorkGroup[] groups)
        => _ctx.Render<WaitingWorkList>(parameters => parameters.Add(p => p.Groups, groups));

    [Fact(DisplayName = "Should show each line's count and text, linked to the work")]
    public void Render_ShouldShowLine_WhenWorkIsWaiting()
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(moduleName: "Addresses", lines:
            [WaitingWorkFactory.Create(count: 12, plural: "addresses need verification", href: "/management/addresses?status=unverified")]);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find("h2").TextContent.ShouldBe("Addresses");
        var link = cut.Find("a.work-line");
        link.GetAttribute("href").ShouldBe("/management/addresses?status=unverified");
        link.TextContent.ShouldContain("12");
        link.TextContent.ShouldContain("addresses need verification");
    }

    [Theory(DisplayName = "Should load a page outside the portal in full, and no other")]
    [InlineData("/management/addresses?status=unverified", null, TestDisplayName = "A portal page")]
    [InlineData("management/addresses", null, TestDisplayName = "A portal page with no leading slash")]
    [InlineData("/tournaments?season=1", "false", TestDisplayName = "A public page")]
    public void Render_ShouldTurnOffEnhancedNavigation_WhenLinkLeavesPortal(string href, string? expected)
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(lines: [WaitingWorkFactory.Create(href: href)]);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find("a.work-line").GetAttribute("data-enhance-nav").ShouldBe(expected);
    }

    [Fact(DisplayName = "Should use the singular text for a count of one")]
    public void Render_ShouldUseSingular_WhenCountIsOne()
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(lines: [WaitingWorkFactory.Create(count: 1)]);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find("a.work-line").TextContent.ShouldContain(WaitingWorkFactory.ValidSingular);
    }

    [Fact(DisplayName = "Should hide a module with nothing waiting")]
    public void Render_ShouldHideModule_WhenNothingIsWaitingInIt()
    {
        // Arrange
        var busy = WaitingWorkGroupFactory.Create(moduleName: "Busy");
        var clear = WaitingWorkGroupFactory.Create(moduleName: "Clear", lines: []);

        // Act
        var cut = Render(busy, clear);

        // Assert
        cut.FindAll("h2").Select(heading => heading.TextContent).ShouldBe(["Busy"]);
    }

    [Fact(DisplayName = "Should say nothing is waiting when every count arrived and none has work")]
    public void Render_ShouldSayNothingIsWaiting_WhenEveryCountIsZero()
    {
        // Arrange
        var first = WaitingWorkGroupFactory.Create(lines: []);
        var second = WaitingWorkGroupFactory.Create(lines: []);

        // Act
        var cut = Render(first, second);

        // Assert
        cut.Find(".work[aria-live=polite] .work-empty h2").TextContent.ShouldBe("Nothing is waiting");
    }

    [Theory(DisplayName = "Should never say nothing is waiting while a count is missing")]
    [InlineData(WaitingWorkStatus.Loading, TestDisplayName = "Still loading")]
    [InlineData(WaitingWorkStatus.Failed, TestDisplayName = "Failed")]
    public void Render_ShouldNotSayNothingIsWaiting_WhenACountIsMissing(WaitingWorkStatus status)
    {
        // Arrange
        var clear = WaitingWorkGroupFactory.Create(lines: []);
        var missing = WaitingWorkGroupFactory.Create(status: status);

        // Act
        var cut = Render(clear, missing);

        // Assert
        cut.Markup.ShouldNotContain("Nothing is waiting");
    }

    [Fact(DisplayName = "Should show a failed count beside the ones that loaded, and ask again on request")]
    public async Task Click_ShouldRaiseRetry_WhenCountFailed()
    {
        // Arrange
        WaitingWorkGroup? retried = null;
        var failed = WaitingWorkGroupFactory.Create(moduleName: "Addresses", status: WaitingWorkStatus.Failed);
        var loaded = WaitingWorkGroupFactory.Create(moduleName: "Pay for work");
        var cut = _ctx.Render<WaitingWorkList>(parameters => parameters
            .Add(p => p.Groups, [failed, loaded])
            .Add(p => p.OnRetry, group => retried = group));

        // Act
        await cut.Find(".work-failed button").ClickAsync(new());

        // Assert
        cut.Markup.ShouldContain("Could not check Addresses");
        cut.FindAll("a.work-line").Count.ShouldBe(1);
        retried.ShouldBe(failed);
    }

    [Theory(DisplayName = "Should mark the list busy only while a count is loading")]
    [InlineData(WaitingWorkStatus.Loading, "true", TestDisplayName = "Loading is busy")]
    [InlineData(WaitingWorkStatus.Loaded, "false", TestDisplayName = "Loaded is not busy")]
    [InlineData(WaitingWorkStatus.Failed, "false", TestDisplayName = "Failed is not busy")]
    public void Render_ShouldMarkBusy_WhenLoading(WaitingWorkStatus status, string expected)
    {
        // Arrange
        var group = WaitingWorkGroupFactory.Create(status: status);

        // Act
        var cut = Render(group);

        // Assert
        cut.Find(".work").GetAttribute("aria-busy").ShouldBe(expected);
    }
}