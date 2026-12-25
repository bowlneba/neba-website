using Bunit;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Fines;

namespace Neba.Website.Tests.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class FineDialogTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private int _closed;
    private int _reloaded;

    public FineDialogTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddLogging();
    }

    public void Dispose() => _ctx.Dispose();

    private static Task PressAsync<TComponent>(IRenderedComponent<TComponent> cut, string text)
        where TComponent : Microsoft.AspNetCore.Components.IComponent
        => cut.FindAll("button").First(button => button.TextContent.Trim() == text).ClickAsync();

    private IRenderedComponent<FineDialog> Render(Func<Task<ErrorOr<Success>?>> save, bool isDirty = false, bool isReady = true)
        => _ctx.Render<FineDialog>(parameters => parameters
            .Add(c => c.Title, "Give a fine")
            .Add(c => c.SaveLabel, "Save fine")
            .Add(c => c.IsDirty, isDirty)
            .Add(c => c.IsReady, isReady)
            .Add(c => c.OnSaveAsync, save)
            .Add(c => c.OnClose, () => _closed++)
            .Add(c => c.OnReload, () => _reloaded++)
            .Add(c => c.ChildContent, "<p>form</p>"));

    private static Func<Task<ErrorOr<Success>?>> Answer(Error error)
        => () => Task.FromResult<ErrorOr<Success>?>(error);

    [Fact(DisplayName = "While saving, the dialog should be busy and stay open")]
    public async Task Save_ShouldBeBusy()
    {
        // Arrange
        var answer = new TaskCompletionSource<ErrorOr<Success>?>();
        // The test makes the task and finishes it, so nothing can deadlock.
#pragma warning disable VSTHRD003
        var cut = Render(() => answer.Task);
#pragma warning restore VSTHRD003

        // Act
        var saving = PressAsync(cut, "Save fine");
        await PressAsync(cut, "Cancel");

        // Assert
        cut.Find(".fine-dialog-save").TextContent.Trim().ShouldBe("Saving...");
        cut.Find(".fine-dialog-save").HasAttribute("disabled").ShouldBeTrue();
        _closed.ShouldBe(0);
        answer.SetResult(Result.Success);
        await saving;
    }

    [Fact(DisplayName = "The dialog should not save before it is ready")]
    public void Save_ShouldBeOff_WhenNotReady()
    {
        // Arrange

        // Act
        var cut = Render(() => Task.FromResult<ErrorOr<Success>?>(Result.Success), isReady: false);

        // Assert
        cut.Find(".fine-dialog-save").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "A conflict should show the reason, keep Save on and offer Reload")]
    public async Task Save_ShouldOfferReload_OnConflict()
    {
        // Arrange
        var cut = Render(Answer(Error.Conflict("Fine.Changed", "Someone else changed this fine.")));

        // Act
        await PressAsync(cut, "Save fine");
        await PressAsync(cut, "Reload");

        // Assert
        cut.Find("[role=alert]").TextContent.ShouldContain("Someone else changed this fine.");
        cut.Find(".fine-dialog-save").HasAttribute("disabled").ShouldBeFalse();
        _reloaded.ShouldBe(1);
    }

    [Fact(DisplayName = "After no answer, Save should go off and Cancel should load the lists again")]
    public async Task Cancel_ShouldReload_AfterNoAnswer()
    {
        // Arrange
        var cut = Render(Answer(Error.Failure("Fine.NoAnswer", "No answer.")), isDirty: true);
        await PressAsync(cut, "Save fine");

        // Act
        await PressAsync(cut, "Cancel");

        // Assert
        cut.Find(".fine-dialog-save").HasAttribute("disabled").ShouldBeTrue();
        _reloaded.ShouldBe(1);
        _closed.ShouldBe(0);
    }

    [Fact(DisplayName = "Cancel with nothing typed should close")]
    public async Task Cancel_ShouldClose_WhenClean()
    {
        // Arrange
        var cut = Render(() => Task.FromResult<ErrorOr<Success>?>(null));

        // Act
        await PressAsync(cut, "Cancel");

        // Assert
        _closed.ShouldBe(1);
    }

    [Fact(DisplayName = "Cancel with unsaved input should ask first")]
    public async Task Cancel_ShouldAsk_WhenDirty()
    {
        // Arrange
        var cut = Render(() => Task.FromResult<ErrorOr<Success>?>(null), isDirty: true);

        // Act
        await PressAsync(cut, "Cancel");
        var closedBeforeDiscard = _closed;
        await PressAsync(cut, "Discard");

        // Assert
        closedBeforeDiscard.ShouldBe(0);
        _closed.ShouldBe(1);
    }
}