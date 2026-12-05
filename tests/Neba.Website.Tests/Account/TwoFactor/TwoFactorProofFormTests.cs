using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Account.TwoFactor;

namespace Neba.Website.Tests.Account.TwoFactor;

[UnitTest]
[Component("Website.Account.TwoFactor.TwoFactorProofForm")]
public sealed class TwoFactorProofFormTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public TwoFactorProofFormTests() => _ctx.JSInterop.Mode = JSRuntimeMode.Loose;

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Should show what the step does and ask for the password and an app code")]
    public void Render_ShouldAskForPasswordAndAppCode()
    {
        // Arrange

        // Act
        var cut = Render();

        // Assert
        cut.Find("h1").TextContent.ShouldBe("Make new recovery codes");
        cut.Markup.ShouldContain("Your old codes stop working.");
        cut.Find("#two-factor-password").GetAttribute("autocomplete").ShouldBe("current-password");
        cut.Find("#two-factor-code").GetAttribute("autocomplete").ShouldBe("one-time-code");
        cut.Find("#two-factor-code").GetAttribute("inputmode").ShouldBe("numeric");
        cut.Find(".two-factor-switch").TextContent.Trim().ShouldBe("Use a recovery code instead");
        _ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact(DisplayName = "A recovery code field should keep the keyboard from changing what is typed")]
    public void Render_ShouldDescribeTheRecoveryCodeField()
    {
        // Arrange

        // Act
        var cut = Render(isRecoveryCode: true);

        // Assert
        var input = cut.Find("#two-factor-code");
        input.GetAttribute("autocomplete").ShouldBe("off");
        input.GetAttribute("autocapitalize").ShouldBe("characters");
        input.GetAttribute("spellcheck").ShouldBe("false");
    }

    [Fact(DisplayName = "Switching the kind of code should clear what was typed")]
    public async Task Switch_ShouldClearTheCodeAndChangeKind()
    {
        // Arrange
        string? code = null;
        bool? isRecoveryCode = null;
        var cut = _ctx.Render<TwoFactorProofForm>(parameters => Base(parameters)
            .Add(form => form.IsRecoveryCode, false)
            .Add(form => form.Code, "123456")
            .Add(form => form.CodeChanged, value => code = value)
            .Add(form => form.IsRecoveryCodeChanged, value => isRecoveryCode = value));

        // Act
        await cut.InvokeAsync(() => cut.Find(".two-factor-switch").Click());

        // Assert
        code.ShouldBe(string.Empty);
        isRecoveryCode.ShouldBe(true);
    }

    [Fact(DisplayName = "Field errors should be tied to their fields")]
    public void Render_ShouldTieErrorsToFields()
    {
        // Arrange

        // Act
        var cut = _ctx.Render<TwoFactorProofForm>(parameters => Base(parameters)
            .Add(form => form.IsRecoveryCode, false)
            .Add(form => form.PasswordError, "Password is incorrect.")
            .Add(form => form.CodeError, "That code is incorrect."));

        // Assert
        cut.Find("#two-factor-password").GetAttribute("aria-describedby").ShouldBe("two-factor-password-error");
        cut.Find("#two-factor-code").GetAttribute("aria-describedby").ShouldBe("two-factor-code-error");
        cut.Find("#two-factor-code-error").TextContent.ShouldBe("That code is incorrect.");
    }

    private IRenderedComponent<TwoFactorProofForm> Render(bool isRecoveryCode = false)
        => _ctx.Render<TwoFactorProofForm>(parameters => Base(parameters).Add(form => form.IsRecoveryCode, isRecoveryCode));

    private static ComponentParameterCollectionBuilder<TwoFactorProofForm> Base(ComponentParameterCollectionBuilder<TwoFactorProofForm> parameters)
        => parameters
            .Add(form => form.Title, "Make new recovery codes")
            .Add(form => form.Subtitle, "Your old codes stop working.")
            .Add(form => form.SubmitLabel, "Make new codes")
            .Add(form => form.Password, string.Empty)
            .Add(form => form.OnSubmit, () => { })
            .Add(form => form.OnCancel, () => { });
}