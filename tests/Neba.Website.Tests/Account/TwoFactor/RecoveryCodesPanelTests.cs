using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.TwoFactor;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.TwoFactor.RecoveryCodesPanel")]
public sealed class RecoveryCodesPanelTests : IDisposable
{
    private static readonly string[] Codes = ["AAAAA-11111", "BBBBB-22222"];

    private readonly BunitContext _ctx;
    private readonly BunitJSModuleInterop _module;
    private readonly BunitJSModuleInterop _wiring;

    public RecoveryCodesPanelTests()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _module = _ctx.JSInterop.SetupModule("./Account/TwoFactor/RecoveryCodesPanel.razor.js");
        _wiring = _module.SetupModule(invocation => invocation.Identifier == "initialize");
        _wiring.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddSingleton(NullLogger<RecoveryCodesPanel>.Instance);
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should list every code and wire copy and download in the browser")]
    public void Render_ShouldListCodesAndWireButtons()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.FindAll("li[data-code]").Select(item => item.TextContent).ShouldBe(Codes);
        cut.Find("button[data-copy]").GetAttribute("data-copy").ShouldBe("Codes copied.");
        cut.Find("button[data-download]").GetAttribute("data-download").ShouldBe("bowlneba-recovery-codes.txt");
        cut.Find("[data-status]").GetAttribute("role").ShouldBe("status");
        cut.Find("h1").GetAttribute("tabindex").ShouldBe("-1");
        _ctx.JSInterop.VerifyFocusAsyncInvoke();
        _module.VerifyInvoke("initialize");
    }

    [Fact(DisplayName = "Should show the next step under the checkbox")]
    public void Render_ShouldShowChildContent()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.Find("#next-step").TextContent.ShouldBe("Next");
    }

    [Theory(DisplayName = "Should say whether the person has saved the codes")]
    [InlineData(true, TestDisplayName = "Checked")]
    [InlineData(false, TestDisplayName = "Cleared")]
    public async Task Checkbox_ShouldReportWhetherSaved(bool value)
    {
        // Arrange
        bool? reported = null;
        var cut = Render(saved: !value, onSavedChanged: saved => reported = saved);

        // Act
        await cut.InvokeAsync(() => cut.Find("input.recovery-saved").Change(value));

        // Assert
        reported.ShouldBe(value);
    }

    [Fact(DisplayName = "Should stop listening when it goes away")]
    public async Task Dispose_ShouldRemoveTheListener()
    {
        // Arrange
        Render();

        // Act
        await _ctx.DisposeComponentsAsync();

        // Assert
        _wiring.VerifyInvoke("dispose");
    }

    [Fact(DisplayName = "Should go away quietly when the circuit has already disconnected")]
    public async Task Dispose_ShouldNotThrow_WhenCircuitIsGone()
    {
        // Arrange
        _wiring.SetupVoid("dispose").SetException(new JSDisconnectedException("gone"));
        Render();

        // Act
        var exception = await Record.ExceptionAsync(() => _ctx.DisposeComponentsAsync());

        // Assert
        exception.ShouldBeNull();
        _ctx.Renderer.UnhandledException.IsCompleted.ShouldBeFalse();
    }

    private IRenderedComponent<RecoveryCodesPanel> Render(bool saved = false, Action<bool>? onSavedChanged = null)
        => _ctx.Render<RecoveryCodesPanel>(parameters => parameters
            .Add(panel => panel.Codes, Codes)
            .Add(panel => panel.Saved, saved)
            .Add(panel => panel.SavedChanged, value => onSavedChanged?.Invoke(value))
            .Add(panel => panel.ChildContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<p id=\"next-step\">Next</p>"))));
}