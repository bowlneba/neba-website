using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Components;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.DirtyFormGuard")]
public sealed class DirtyFormGuardTests : IDisposable
{
    private readonly BunitContext _ctx;

    public DirtyFormGuardTests()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Disposing the guard should tell the script to stop watching")]
    public async Task Dispose_ShouldStopWatching_WhenWatching()
    {
        // Arrange
        var module = _ctx.JSInterop.SetupModule("./Components/DirtyFormGuard.razor.js");
        var watch = module.SetupModule(invocation => invocation.Identifier == "watch");
        var dispose = watch.SetupVoid("dispose");
        dispose.SetVoidResult();
        _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, false));

        // Act
        await _ctx.DisposeComponentsAsync();

        // Assert
        dispose.VerifyInvoke("dispose");
    }

    [Fact(DisplayName = "A guard removed while its watch is being set up should still stop watching")]
    public async Task Dispose_ShouldStopWatching_WhenRemovedBeforeWatchAnswers()
    {
        // Arrange
        var pending = new TaskCompletionSource<IJSObjectReference>();
        var watch = new Mock<IJSObjectReference>(MockBehavior.Strict);
        watch.Setup(x => x.InvokeAsync<IJSVoidResult>("dispose", It.IsAny<object?[]?>()))
            .ReturnsAsync(Mock.Of<IJSVoidResult>(MockBehavior.Strict));
        watch.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var module = new Mock<IJSObjectReference>(MockBehavior.Strict);
        module.Setup(x => x.InvokeAsync<IJSObjectReference>("watch", It.IsAny<object?[]?>()))
            .Returns(new ValueTask<IJSObjectReference>(pending.Task));
        module.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var runtime = new Mock<IJSRuntime>(MockBehavior.Strict);
        runtime.Setup(x => x.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]?>()))
            .ReturnsAsync(module.Object);
        _ctx.Services.AddSingleton(runtime.Object);
        _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, false));
        await _ctx.DisposeComponentsAsync();

        // Act
        await _ctx.Renderer.Dispatcher.InvokeAsync(() => pending.SetResult(watch.Object));

        // Assert
        watch.Verify(x => x.InvokeAsync<IJSVoidResult>("dispose", It.IsAny<object?[]?>()), Times.Once);
        watch.Verify(x => x.DisposeAsync(), Times.Once);
    }

    [Fact(DisplayName = "A circuit that drops before the guard watches links should be logged")]
    public void Render_ShouldLog_WhenCircuitDropsBeforeWatch()
    {
        // Arrange
        var logger = new FakeLogger<DirtyFormGuard>();
        _ctx.Services.AddSingleton<ILogger<DirtyFormGuard>>(logger);
        var runtime = new Mock<IJSRuntime>(MockBehavior.Strict);
        var modalModule = new Mock<IJSObjectReference>(MockBehavior.Strict);
        modalModule.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        runtime.Setup(x => x.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]?>()))
            .ReturnsAsync((string _, object?[]? args) => (string)args![0]! == "./Components/DirtyFormGuard.razor.js"
                ? throw new JSDisconnectedException("gone")
                : modalModule.Object);
        _ctx.Services.AddSingleton(runtime.Object);

        // Act
        _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, false));

        // Assert
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("Not watching links");
    }

    [Fact(DisplayName = "A circuit that drops before the guard is disposed should be logged")]
    public async Task Dispose_ShouldLog_WhenCircuitHasDropped()
    {
        // Arrange
        var logger = new FakeLogger<DirtyFormGuard>();
        _ctx.Services.AddSingleton<ILogger<DirtyFormGuard>>(logger);
        var module = _ctx.JSInterop.SetupModule("./Components/DirtyFormGuard.razor.js");
        var watch = module.SetupModule(invocation => invocation.Identifier == "watch");
        watch.SetupVoid("dispose").SetException(new JSDisconnectedException("gone"));
        _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, false));

        // Act
        await _ctx.DisposeComponentsAsync();

        // Assert
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain("disposal skipped");
    }

    [Fact(DisplayName = "Should not show a confirmation prompt when navigating away and the form is not dirty")]
    public void Navigate_ShouldNotShowPrompt_WhenFormIsNotDirty()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, false));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();

        // Act
        nav.NavigateTo("/news");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
        nav.Uri.ShouldEndWith("/news");
    }

    [Fact(DisplayName = "Should show a confirmation prompt and block navigation when the form is dirty")]
    public void Navigate_ShouldShowPromptAndBlockNavigation_WhenFormIsDirty()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        var originalUri = nav.Uri;

        // Act
        nav.NavigateTo("/news");

        // Assert
        cut.Find(".neba-modal-backdrop").ShouldNotBeNull();
        nav.Uri.ShouldBe(originalUri);
    }

    [Fact(DisplayName = "Should complete navigation when the user confirms leaving")]
    public void Confirm_ShouldCompleteNavigation_WhenUserConfirmsLeaving()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");

        // Act
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Assert
        nav.Uri.ShouldEndWith("/news");
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should not re-show the prompt when the confirmed navigation's check fires again for the same target")]
    public void Confirm_ShouldNotReShowPrompt_WhenLocationChangingCheckFiresTwiceForConfirmedNavigation()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Act - simulate the router re-invoking the location-changing check a second time for the
        // same already-confirmed navigation (the scenario that caused a duplicate prompt)
        nav.NavigateTo("/news");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should stay on the page and close the prompt when the user cancels leaving")]
    public void Cancel_ShouldStayOnPageAndClosePrompt_WhenUserCancelsLeaving()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        var originalUri = nav.Uri;
        nav.NavigateTo("/news");

        // Act
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Assert
        nav.Uri.ShouldBe(originalUri);
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Should render default title, message, and button labels")]
    public void Render_ShouldShowDefaultLabels_WhenNotSpecified()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();

        // Act
        nav.NavigateTo("/news");

        // Assert
        cut.Markup.ShouldContain("Discard unsaved changes?");
        cut.Markup.ShouldContain("You have unsaved changes. If you leave this page now, they will be lost.");
        cut.Find("button.confirm-action-modal-confirm").TextContent.Trim().ShouldBe("Leave");
        cut.Find("button.confirm-action-modal-cancel").TextContent.ShouldBe("Stay");
    }

    [Fact(DisplayName = "Should prompt again for another target after one confirmed leave, while the page stays mounted")]
    public void Navigate_ShouldShowPromptAgain_WhenLeavingForAnotherTargetAfterOneConfirmedLeave()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Act
        nav.NavigateTo("/tournaments");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
        nav.Uri.ShouldEndWith("/news");
    }

    [Fact(DisplayName = "Should forget the confirmed target once a navigation goes somewhere else")]
    public void Navigate_ShouldShowPromptForConfirmedTarget_WhenAnotherNavigationCameBetween()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");
        cut.Find("button.confirm-action-modal-confirm").Click();
        nav.NavigateTo("/tournaments");
        cut.Find("button.confirm-action-modal-cancel").Click();
        nav.NavigateTo("/sponsors");
        cut.Find("button.confirm-action-modal-confirm").Click();

        // Act
        nav.NavigateTo("/news");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
        nav.Uri.ShouldEndWith("/sponsors");
    }

    [Fact(DisplayName = "Should prompt again after the user chose to stay")]
    public void Navigate_ShouldShowPromptAgain_WhenUserCancelledBefore()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");
        cut.Find("button.confirm-action-modal-cancel").Click();

        // Act
        nav.NavigateTo("/news");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "Should pass a navigation that keeps the form without a prompt, handing over the absolute target")]
    public void Navigate_ShouldNotShowPrompt_WhenNavigationKeepsForm()
    {
        // Arrange
        Uri? asked = null;
        var cut = _ctx.Render<DirtyFormGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.KeepsForm, target =>
            {
                asked = target;
                return true;
            }));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();

        // Act
        nav.NavigateTo("/news?page=2");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
        nav.Uri.ShouldEndWith("/news?page=2");
        asked.ShouldBe(new Uri(nav.Uri));
    }

    [Fact(DisplayName = "Should prompt for a navigation that does not keep the form")]
    public void Navigate_ShouldShowPrompt_WhenNavigationDoesNotKeepForm()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.KeepsForm, _ => false));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();

        // Act
        nav.NavigateTo("/news");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "Should stay on guard for the next navigation after one that kept the form")]
    public void Navigate_ShouldShowPrompt_WhenLeavingAfterANavigationThatKeptForm()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.KeepsForm, target => target.AbsolutePath == "/news"));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/news");

        // Act
        nav.NavigateTo("/tournaments");

        // Assert
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
        nav.Uri.ShouldEndWith("/news");
    }

    [Fact(DisplayName = "The script should be told to watch once the guard is on screen")]
    public void Render_ShouldWatchNavigation_WhenFirstShown()
    {
        // Arrange
        var module = _ctx.JSInterop.SetupModule("./Components/DirtyFormGuard.razor.js");
        module.SetupModule(invocation => invocation.Identifier == "watch");

        // Act
        _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, false));

        // Assert
        module.VerifyInvoke("watch");
    }

    [Theory(DisplayName = "A link or Back should be let through when nothing would be lost")]
    [InlineData(false, "/news", TestDisplayName = "Clean form")]
    [InlineData(true, "#main-content-of-this-page", TestDisplayName = "A fragment of this page")]
    public async Task MayFollow_ShouldAllow_WhenNothingWouldBeLost(bool isDirty, string target)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(target);
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, isDirty));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        var absolute = target.StartsWith('#', StringComparison.Ordinal) ? nav.Uri + target : target;

        // Act
        var stayAt = await cut.InvokeAsync(() => cut.Instance.MayFollow(absolute));

        // Assert
        stayAt.ShouldBeNull();
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A link or Back that keeps the form should be let through")]
    public async Task MayFollow_ShouldAllow_WhenNavigationKeepsForm()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p
            .Add(x => x.IsDirty, true)
            .Add(x => x.KeepsForm, target => target.Query == "?page=2"));

        // Act
        var stayAt = await cut.InvokeAsync(() => cut.Instance.MayFollow("/news?page=2"));

        // Assert
        stayAt.ShouldBeNull();
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A link or Back away from a dirty form should be refused, with the prompt and this page's address")]
    public async Task MayFollow_ShouldRefuseAndPrompt_WhenFormIsDirty()
    {
        // Arrange
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();

        // Act
        var stayAt = await cut.InvokeAsync(() => cut.Instance.MayFollow("/news"));

        // Assert
        stayAt.ShouldBe(nav.Uri);
        cut.FindAll(".neba-modal-backdrop").ShouldNotBeEmpty();
    }

    [Theory(DisplayName = "The answer to a held link should go back to the script, which does the navigating")]
    [InlineData("button.confirm-action-modal-confirm", "leave", TestDisplayName = "Leave")]
    [InlineData("button.confirm-action-modal-cancel", "stay", TestDisplayName = "Stay")]
    public async Task Answer_ShouldTellScript_WhenLinkWasHeld(string button, string expected)
    {
        // Arrange
        var module = _ctx.JSInterop.SetupModule("./Components/DirtyFormGuard.razor.js");
        var watch = module.SetupModule(invocation => invocation.Identifier == "watch");
        var answer = watch.SetupVoid(expected);
        answer.SetVoidResult();
        var cut = _ctx.Render<DirtyFormGuard>(p => p.Add(x => x.IsDirty, true));
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        var originalUri = nav.Uri;
        await cut.InvokeAsync(() => cut.Instance.MayFollow("/news"));

        // Act
        await cut.Find(button).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        // Assert
        answer.VerifyInvoke(expected);
        nav.Uri.ShouldBe(originalUri);
        cut.FindAll(".neba-modal-backdrop").ShouldBeEmpty();
    }
}