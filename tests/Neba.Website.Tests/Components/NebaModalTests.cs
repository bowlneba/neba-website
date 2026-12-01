using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Components;
using Neba.Website.Tests.TestSupport;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.NebaModal")]
public sealed class NebaModalTests : IDisposable
{
    private readonly BunitContext _ctx;
    private readonly BunitJSInterop _modalModuleInterop;

    public NebaModalTests()
    {
        _ctx = new BunitContext();
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _modalModuleInterop = _ctx.JSInterop.SetupModule("./Components/NebaModal.razor.js");
    }

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should render nothing when IsOpen is false")]
    public void Render_ShouldRenderNothing_WhenIsOpenIsFalse()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, false)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        cut.FindAll(".neba-modal-backdrop").Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should render backdrop when IsOpen is true")]
    public void Render_ShouldRenderBackdrop_WhenIsOpenIsTrue()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        cut.Find(".neba-modal-backdrop").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should enable focus trap when modal opens")]
    public void OnAfterRender_ShouldEnableFocusTrap_WhenModalOpens()
    {
        // Act
        _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        _modalModuleInterop.VerifyInvoke("focusDialog", 1);
        _modalModuleInterop.VerifyInvoke("enableFocusTrap", 1);
    }

    [Theory(DisplayName = "Should tell the script whether to focus the first field")]
    [InlineData(true, TestDisplayName = "Focus a field")]
    [InlineData(false, TestDisplayName = "Stay on the dialog")]
    public void OnAfterRender_ShouldPassFocusFirstField_WhenModalOpens(bool focusFirstField)
    {
        // Arrange

        // Act
        _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.FocusFirstField, focusFirstField)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        _modalModuleInterop.VerifyInvoke("focusDialog", 1)[0].Arguments[1].ShouldBe(focusFirstField);
    }

    [Fact(DisplayName = "Should apply dialog ARIA semantics when modal is open")]
    public void Render_ShouldApplyDialogAriaSemantics_WhenModalIsOpen()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.Title, "Accessible title"));

        // Assert
        var dialog = cut.Find(".neba-modal-content");

        dialog.GetAttribute("role").ShouldBe("dialog");
        dialog.GetAttribute("aria-modal").ShouldBe("true");
        dialog.GetAttribute("aria-label").ShouldBeNull();

        var labelledBy = dialog.GetAttribute("aria-labelledby") ?? string.Empty;
        labelledBy.ShouldNotBeEmpty();
        var titleClassName = cut.Find($"#{labelledBy}").ClassName ?? string.Empty;
        titleClassName.ShouldContain("neba-modal-title");

        var describedBy = dialog.GetAttribute("aria-describedby") ?? string.Empty;
        describedBy.ShouldNotBeEmpty();
        var bodyClassName = cut.Find($"#{describedBy}").ClassName ?? string.Empty;
        bodyClassName.ShouldContain("neba-modal-body");
    }

    [Fact(DisplayName = "Should omit aria-labelledby when title is not provided")]
    public void Render_ShouldOmitAriaLabelledBy_WhenTitleIsNotProvided()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        var dialog = cut.Find(".neba-modal-content");

        dialog.GetAttribute("aria-labelledby").ShouldBeNull();
        dialog.GetAttribute("aria-label").ShouldBe("Dialog");
    }

    [Fact(DisplayName = "Should render title when Title is provided")]
    public void Render_ShouldRenderTitle_WhenTitleIsProvided()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.Title, "Test Title"));

        // Assert
        cut.Find(".neba-modal-header").ShouldNotBeNull();
        cut.Markup.ShouldContain("Test Title");
    }

    [Fact(DisplayName = "Should not render header when Title is null")]
    public void Render_ShouldNotRenderHeader_WhenTitleIsNull()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        cut.FindAll(".neba-modal-header").Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should render close button when ShowCloseButton is true")]
    public void Render_ShouldRenderCloseButton_WhenShowCloseButtonIsTrue()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.Title, "Modal Title")
            .Add(x => x.ShowCloseButton, true));

        // Assert
        cut.Find(".neba-modal-close").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should not render close button when ShowCloseButton is false")]
    public void Render_ShouldNotRenderCloseButton_WhenShowCloseButtonIsFalse()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.Title, "Modal Title")
            .Add(x => x.ShowCloseButton, false));

        // Assert
        cut.FindAll(".neba-modal-close").Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should render child content when provided")]
    public void Render_ShouldRenderChildContent_WhenProvided()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.ChildContent, builder => builder.AddMarkupContent(0, "<p>Modal body content</p>")));

        // Assert
        cut.Find(".neba-modal-body").ShouldNotBeNull();
        cut.Markup.ShouldContain("Modal body content");
    }

    [Fact(DisplayName = "Should render footer when FooterContent is provided")]
    public void Render_ShouldRenderFooter_WhenFooterContentProvided()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.FooterContent, builder => builder.AddMarkupContent(0, "<button>OK</button>")));

        // Assert
        cut.Find(".neba-modal-footer").ShouldNotBeNull();
        cut.Markup.ShouldContain("OK");
    }

    [Fact(DisplayName = "Should not render footer when FooterContent is null")]
    public void Render_ShouldNotRenderFooter_WhenFooterContentIsNull()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        cut.FindAll(".neba-modal-footer").Count.ShouldBe(0);
    }

    [Fact(DisplayName = "Should invoke OnClose when close button is clicked")]
    public async Task HandleClose_ShouldInvokeOnClose_WhenCloseButtonClicked()
    {
        // Arrange
        var closeCalled = false;

        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true))
            .Add(x => x.Title, "Modal Title")
            .Add(x => x.ShowCloseButton, true));

        // Act
        await cut.Find(".neba-modal-close").ClickAsync(new());

        // Assert
        closeCalled.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should invoke OnClose when backdrop is clicked and CloseOnBackdropClick is true")]
    public async Task HandleBackdropClick_ShouldInvokeOnClose_WhenCloseOnBackdropClickIsTrue()
    {
        // Arrange
        var closeCalled = false;

        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true))
            .Add(x => x.CloseOnBackdropClick, true));

        // Act
        await cut.Find(".neba-modal-backdrop").ClickAsync(new());

        // Assert
        closeCalled.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should not invoke OnClose when backdrop is clicked and CloseOnBackdropClick is false")]
    public async Task HandleBackdropClick_ShouldNotInvokeOnClose_WhenCloseOnBackdropClickIsFalse()
    {
        // Arrange
        var closeCalled = false;

        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true))
            .Add(x => x.CloseOnBackdropClick, false));

        // Act
        await cut.Find(".neba-modal-backdrop").ClickAsync(new());

        // Assert
        closeCalled.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should invoke OnClose when Escape is pressed and escape close is enabled")]
    public async Task HandleKeyDown_ShouldInvokeOnClose_WhenEscapePressedAndEscapeCloseIsEnabled()
    {
        // Arrange
        var closeCalled = false;

        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true))
            .Add(x => x.ShowCloseButton, false)
            .Add(x => x.CloseOnBackdropClick, true));

        // Act
        await cut.Find(".neba-modal-content")
            .TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Escape" });

        // Assert
        closeCalled.ShouldBeTrue();
    }

    [Fact(DisplayName = "Should not invoke OnClose when Escape is pressed and escape close is disabled")]
    public async Task HandleKeyDown_ShouldNotInvokeOnClose_WhenEscapePressedAndEscapeCloseIsDisabled()
    {
        // Arrange
        var closeCalled = false;

        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closeCalled = true))
            .Add(x => x.ShowCloseButton, false)
            .Add(x => x.CloseOnBackdropClick, false));

        // Act
        await cut.Find(".neba-modal-content")
            .TriggerEventAsync("onkeydown", new KeyboardEventArgs { Key = "Escape" });

        // Assert
        closeCalled.ShouldBeFalse();
    }

    [Fact(DisplayName = "Should apply CssClass to modal content when provided")]
    public void Render_ShouldApplyCssClass_WhenProvided()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.CssClass, "my-custom-class"));

        // Assert
        cut.Find(".neba-modal-content.my-custom-class").ShouldNotBeNull();
    }

    [Fact(DisplayName = "Should apply MaxWidth to modal container when provided")]
    public void Render_ShouldApplyMaxWidthStyle_WhenProvided()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.MaxWidth, "700px"));

        // Assert
        var containerStyle = cut.Find(".neba-modal-container").GetAttribute("style") ?? string.Empty;

        containerStyle.ShouldContain("max-width: 700px;");
    }

    [Fact(DisplayName = "Should apply the base z-index to the backdrop when Nested is false")]
    public void Render_ShouldApplyBaseZIndex_WhenNestedIsFalse()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.Nested, false));

        // Assert
        var backdropStyle = cut.Find(".neba-modal-backdrop").GetAttribute("style") ?? string.Empty;

        backdropStyle.ShouldContain("z-index: 1000 !important;");
    }

    [Fact(DisplayName = "Should apply a raised z-index to the backdrop when Nested is true")]
    public void Render_ShouldApplyRaisedZIndex_WhenNestedIsTrue()
    {
        // Act
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { }))
            .Add(x => x.Nested, true));

        // Assert
        var backdropStyle = cut.Find(".neba-modal-backdrop").GetAttribute("style") ?? string.Empty;

        backdropStyle.ShouldContain("z-index: 1100 !important;");
    }

    [Fact(DisplayName = "Opening before the script has loaded still moves focus into the dialog")]
    public async Task Open_ShouldFocusDialog_WhenScriptLoadsLate()
    {
        // Arrange
        await using var js = new DeferredImportJsRuntime();
        _ctx.Services.AddSingleton<IJSRuntime>(js);
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, false)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));
        cut.Render(p => p.Add(x => x.IsOpen, true));

        // Act: completing on the renderer's dispatcher runs the rest of the render before this returns.
        await cut.InvokeAsync(js.CompleteImport);

        // Assert
        js.Calls.ShouldContain("focusDialog");
        js.Calls.ShouldContain("enableFocusTrap");
    }

    [Fact(DisplayName = "A dialog that stays closed should make no script calls after loading")]
    public void OnAfterRender_ShouldMakeNoCalls_WhenStaysClosed()
    {
        // Arrange
        var cut = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, false)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Act
        cut.Render(p => p.Add(x => x.Title, "Again"));

        // Assert
        _modalModuleInterop.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "Opening should lock page scroll under the dialog's own owner id")]
    public void OnAfterRender_ShouldLockScrollWithOwnerId()
    {
        // Arrange
        var first = _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Act
        _ctx.Render<NebaModal>(p => p
            .Add(x => x.IsOpen, true)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => { })));

        // Assert
        var calls = _modalModuleInterop.Invocations["setBodyOverflow"];
        calls.Select(c => c.Arguments[1]).ShouldAllBe(argument => Equals(argument, true));
        calls.Select(c => c.Arguments[0]).Distinct().Count().ShouldBe(2);
        first.ShouldNotBeNull();
    }
}