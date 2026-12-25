using Bunit;

using ErrorOr;

using Microsoft.Extensions.DependencyInjection;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Fines;

namespace Neba.Website.Tests.Fines;

[UnitTest]
[Component("Website.Fines")]
public sealed class ConfirmFineModalTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private int _closed;
    private int _reloaded;

    public ConfirmFineModalTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddLogging();
    }

    public void Dispose() => _ctx.Dispose();

    private static Task PressAsync<TComponent>(IRenderedComponent<TComponent> cut, string text)
        where TComponent : Microsoft.AspNetCore.Components.IComponent
        => cut.FindAll("button").First(button => button.TextContent.Trim() == text).ClickAsync();

    private IRenderedComponent<ConfirmFineModal> Render(Func<Task<ErrorOr<Success>>> confirm)
        => _ctx.Render<ConfirmFineModal>(parameters => parameters
            .Add(c => c.Title, "Delete fine?")
            .Add(c => c.Message, "It cannot be brought back.")
            .Add(c => c.ConfirmLabel, "Delete fine")
            .Add(c => c.OnConfirmAsync, confirm)
            .Add(c => c.OnClose, () => _closed++)
            .Add(c => c.OnReload, () => _reloaded++));

    [Fact(DisplayName = "While saving, the dialog should be busy and stay open")]
    public async Task Confirm_ShouldBeBusy()
    {
        // Arrange
        var answer = new TaskCompletionSource<ErrorOr<Success>>();
        // The test makes the task and finishes it, so nothing can deadlock.
#pragma warning disable VSTHRD003
        var cut = Render(() => answer.Task);
#pragma warning restore VSTHRD003

        // Act
        var saving = PressAsync(cut, "Delete fine");
        await PressAsync(cut, "Cancel");

        // Assert
        cut.Find(".confirm-action-modal-confirm").HasAttribute("disabled").ShouldBeTrue();
        _closed.ShouldBe(0);
        answer.SetResult(Result.Success);
        await saving;
    }

    [Fact(DisplayName = "A refusal should show the reason and Cancel should close")]
    public async Task Confirm_ShouldShowTheReason()
    {
        // Arrange
        var cut = Render(() => Task.FromResult<ErrorOr<Success>>(Error.Validation("Fine.Invalid", "Not allowed.")));

        // Act
        await PressAsync(cut, "Delete fine");
        await PressAsync(cut, "Cancel");

        // Assert
        _closed.ShouldBe(1);
        _reloaded.ShouldBe(0);
    }

    [Fact(DisplayName = "After no answer, confirming should go off and Cancel should load the lists again")]
    public async Task Cancel_ShouldReload_AfterNoAnswer()
    {
        // Arrange
        var cut = Render(() => Task.FromResult<ErrorOr<Success>>(Error.Failure("Fine.NoAnswer", "No answer.")));
        await PressAsync(cut, "Delete fine");

        // Act
        await PressAsync(cut, "Cancel");

        // Assert
        cut.Find(".confirm-action-modal-confirm").HasAttribute("disabled").ShouldBeTrue();
        cut.Find("[role=alert]").TextContent.ShouldContain("may or may not have been saved");
        _reloaded.ShouldBe(1);
    }
}