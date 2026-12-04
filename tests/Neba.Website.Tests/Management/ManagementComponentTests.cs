using Bunit;
using Bunit.TestDoubles;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Help;
using Neba.Website.Server.Management;

namespace Neba.Website.Tests.Management;

[UnitTest]
[Component("Website.Management.Components")]
public sealed class ManagementComponentTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitAuthorizationContext _auth;

    public ManagementComponentTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _auth = _ctx.AddAuthorization();
        _ctx.Services.AddSingleton<HelpDocumentService>();
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "BlockableButton should act when nothing blocks it")]
    public async Task BlockableButton_ShouldAct_WhenNotBlocked()
    {
        // Arrange
        var clicks = 0;
        var cut = _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.OnClick, () => clicks++)
            .AddChildContent("Prepare"));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        clicks.ShouldBe(1);
        cut.Find("button").HasAttribute("aria-disabled").ShouldBeFalse();
        cut.FindAll(".blockable-reason").ShouldBeEmpty();
    }

    [Fact(DisplayName = "BlockableButton should do nothing while blocked, and stay reachable with its reason")]
    public async Task BlockableButton_ShouldNotAct_WhenBlocked()
    {
        // Arrange
        var clicks = 0;
        var cut = _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.BlockedReason, "2026 is not ready.")
            .Add(p => p.OnClick, () => clicks++)
            .AddChildContent("Prepare"));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        var button = cut.Find("button");
        clicks.ShouldBe(0);
        button.HasAttribute("disabled").ShouldBeFalse();
        button.GetAttribute("aria-disabled").ShouldBe("true");
        cut.Find($"#{button.GetAttribute("aria-describedby")}").TextContent.ShouldBe("2026 is not ready.");
    }

    [Fact(DisplayName = "BlockableButton should ignore clicks while busy, and say it is busy")]
    public async Task BlockableButton_ShouldNotAct_WhenBusy()
    {
        // Arrange
        var clicks = 0;
        var cut = _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.IsBusy, true)
            .Add(p => p.OnClick, () => clicks++)
            .AddChildContent("Try again"));

        // Act
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        // Assert
        var button = cut.Find("button");
        clicks.ShouldBe(0);
        button.GetAttribute("aria-busy").ShouldBe("true");
        button.HasAttribute("disabled").ShouldBeFalse();
    }

    [Fact(DisplayName = "BlockableButton should use the classes it is given in place of the primary one")]
    public void BlockableButton_ShouldReplacePrimaryClass_WhenClassIsGiven()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.ButtonClass, "neba-btn-secondary")
            .Add(p => p.OnClick, () => { })
            .AddChildContent("Try again"));

        // Assert
        var button = cut.Find("button");
        button.ClassList.ShouldContain("neba-btn-secondary");
        button.ClassList.ShouldNotContain("neba-btn-primary");
    }

    [Fact(DisplayName = "BlockableButton should give each button its own reason id")]
    public void BlockableButton_ShouldHaveUniqueReasonId_WhenSeveralAreBlocked()
    {
        // Arrange
        IRenderedComponent<BlockableButton> RenderBlocked() => _ctx.Render<BlockableButton>(parameters => parameters
            .Add(p => p.BlockedReason, "No.").Add(p => p.OnClick, () => { }).AddChildContent("Act"));

        // Act
        var first = RenderBlocked().Find(".blockable-reason").Id;
        var second = RenderBlocked().Find(".blockable-reason").Id;

        // Assert
        first.ShouldNotBe(second);
    }

    [Fact(DisplayName = "ManagementPageHeader should show the title, the context and the actions")]
    public void ManagementPageHeader_ShouldShowItsParts_WhenAllAreGiven()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<ManagementPageHeader>(parameters => parameters
            .Add(p => p.Title, "Addresses")
            .Add(p => p.Description, "12 are not verified")
            .Add(p => p.HelpDocName, "management-portal")
            .Add(p => p.Actions, "<a href=\"/x\">Create</a>"));

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Addresses");
        cut.Find("p").TextContent.ShouldBe("12 are not verified");
        cut.Find(".page-head-actions a").TextContent.ShouldBe("Create");
        cut.FindAll("button[aria-label=Help]").Count.ShouldBe(1);
    }

    [Fact(DisplayName = "ManagementPageHeader should leave out what it was not given")]
    public void ManagementPageHeader_ShouldLeaveOutParts_WhenNotGiven()
    {
        // Arrange
        // Act
        var cut = _ctx.Render<ManagementPageHeader>(parameters => parameters.Add(p => p.Title, "Addresses"));

        // Assert
        cut.FindAll("p").ShouldBeEmpty();
        cut.FindAll("button[aria-label=Help]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "NoAccessMessage should say whom to ask")]
    public void NoAccessMessage_ShouldSayWhomToAsk_WhenShown()
    {
        // Arrange
        _auth.SetAuthorized("staff@example.com");

        // Act
        var cut = _ctx.Render<NoAccessMessage>();

        // Assert
        cut.Find("a[href^=mailto]").GetAttribute("href").ShouldBe("mailto:website@bowlneba.com");
        cut.Find("a[href='/']").TextContent.ShouldBe("Back to BowlNEBA");
        cut.FindAll("svg.gutter-ball[aria-hidden=true]").Count.ShouldBe(1);
        cut.Find(".no-access-hint").TextContent.ShouldContain("sign out and back in");
    }

    [Theory(DisplayName = "NoAccessMessage should offer Home only to someone who may open it")]
    [InlineData(true, 1, TestDisplayName = "May open the portal")]
    [InlineData(false, 0, TestDisplayName = "May not open the portal")]
    public void NoAccessMessage_ShouldOfferHome_OnlyWhenPersonMayOpenIt(bool hasAccess, int expected)
    {
        // Arrange
        _auth.SetAuthorized("staff@example.com");
        _auth.SetPolicies(hasAccess ? [ManagementPortal.AccessPolicy] : []);

        // Act
        var cut = _ctx.Render<NoAccessMessage>();

        // Assert
        cut.FindAll("a[href='/management']").Count.ShouldBe(expected);
    }
}