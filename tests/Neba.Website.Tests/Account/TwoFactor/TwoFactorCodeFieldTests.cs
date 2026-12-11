using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.TwoFactor;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.TwoFactorCodeField")]
public sealed class TwoFactorCodeFieldTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public TwoFactorCodeFieldTests() => _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<TwoFactorCodeField> Render(
        bool isRecoveryCode = false,
        string code = "",
        Action<ComponentParameterCollectionBuilder<TwoFactorCodeField>>? configure = null)
        => _ctx.Render<TwoFactorCodeField>(parameters =>
        {
            parameters
                .Add(field => field.IsRecoveryCode, isRecoveryCode)
                .Add(field => field.Code, code);
            configure?.Invoke(parameters);
        });

    [Fact(DisplayName = "Should label the field and set the input for an app code")]
    public void Render_ShouldDescribeTheAppCodeField()
    {
        // Arrange & Act
        var cut = Render();

        // Assert
        cut.Find("label").TextContent.ShouldContain("Code from your app");
        var input = cut.Find("#two-factor-code");
        input.GetAttribute("autocomplete").ShouldBe("one-time-code");
        input.GetAttribute("inputmode").ShouldBe("numeric");
        cut.Find(".two-factor-switch").TextContent.Trim().ShouldBe("Use a recovery code instead");
    }

    [Fact(DisplayName = "Should label the field and set the input for a recovery code")]
    public void Render_ShouldDescribeTheRecoveryCodeField()
    {
        // Arrange & Act
        var cut = Render(isRecoveryCode: true);

        // Assert
        cut.Find("label").TextContent.ShouldContain("Recovery code");
        var input = cut.Find("#two-factor-code");
        input.GetAttribute("autocomplete").ShouldBe("off");
        input.GetAttribute("autocapitalize").ShouldBe("characters");
        input.GetAttribute("spellcheck").ShouldBe("false");
        cut.Find(".two-factor-switch").TextContent.Trim().ShouldBe("Use your app instead");
    }

    [Fact(DisplayName = "Typing should report the new code")]
    public async Task Input_ShouldReportTheCode()
    {
        // Arrange
        string? code = null;
        var cut = Render(configure: p => p.Add(field => field.CodeChanged, value => code = value));

        // Act
        await cut.InvokeAsync(() => cut.Find("#two-factor-code").Input("654321"));

        // Assert
        code.ShouldBe("654321");
    }

    [Fact(DisplayName = "Switching the kind of code should clear the code, flip the kind and not move focus by default")]
    public async Task Switch_ShouldClearTheCodeAndFlipTheKind()
    {
        // Arrange
        string? code = null;
        bool? isRecoveryCode = null;
        var cut = Render(code: "123456", configure: p => p
            .Add(field => field.CodeChanged, value => code = value)
            .Add(field => field.IsRecoveryCodeChanged, value => isRecoveryCode = value));
        var callsBefore = _ctx.JSInterop.Invocations.Count;

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Assert
        code.ShouldBe(string.Empty);
        isRecoveryCode.ShouldBe(true);
        _ctx.JSInterop.Invocations.Count.ShouldBe(callsBefore);
    }

    [Fact(DisplayName = "Switching the kind of code should focus the input when asked to")]
    public async Task Switch_ShouldFocusTheInput_WhenAskedTo()
    {
        // Arrange
        var cut = Render(configure: p => p.Add(field => field.FocusAfterSwitch, true));

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Assert
        _ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact(DisplayName = "FocusAsync should focus the input")]
    public async Task FocusAsync_ShouldFocusTheInput()
    {
        // Arrange
        var cut = Render();

        // Act
        await cut.InvokeAsync(() => cut.Instance.FocusAsync().AsTask());

        // Assert
        _ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact(DisplayName = "Busy should disable the input and the switch link")]
    public void Render_ShouldDisableTheControls_WhenBusy()
    {
        // Arrange & Act
        var cut = Render(configure: p => p.Add(field => field.IsBusy, true));

        // Assert
        cut.Find("#two-factor-code").HasAttribute("disabled").ShouldBeTrue();
        cut.Find(".two-factor-switch").HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact(DisplayName = "Not busy should leave the input and the switch link enabled")]
    public void Render_ShouldEnableTheControls_WhenNotBusy()
    {
        // Arrange & Act
        var cut = Render();

        // Assert
        cut.Find("#two-factor-code").HasAttribute("disabled").ShouldBeFalse();
        cut.Find(".two-factor-switch").HasAttribute("disabled").ShouldBeFalse();
    }

    [Theory(DisplayName = "The input should name the error and the help it is described by")]
    [InlineData(null, null, null, TestDisplayName = "Neither")]
    [InlineData("Wrong.", null, "two-factor-code-error", TestDisplayName = "Error only")]
    [InlineData(null, "code-help", "code-help", TestDisplayName = "Help only")]
    [InlineData("Wrong.", "code-help", "two-factor-code-error code-help", TestDisplayName = "Both")]
    public void Render_ShouldDescribeTheInput(string? error, string? helpId, string? expected)
    {
        // Arrange & Act
        var cut = Render(configure: p =>
        {
            p.Add(field => field.CodeError, error);
            p.Add(field => field.HelpId, helpId);
        });

        // Assert
        cut.Find("#two-factor-code").GetAttribute("aria-describedby").ShouldBe(expected);
        cut.Find("#two-factor-code").GetAttribute("aria-invalid").ShouldBe(error is null ? null : "true");
        (cut.FindAll("#two-factor-code-error").Count).ShouldBe(error is null ? 0 : 1);
    }

    [Fact(DisplayName = "Help content should render under the field")]
    public void Render_ShouldShowTheHelp()
    {
        // Arrange & Act
        var cut = Render(configure: p => p.AddChildContent("<p id=\"code-help\">Wait for the next code.</p>"));

        // Assert
        cut.Find("#code-help").TextContent.ShouldBe("Wait for the next code.");
    }
}
