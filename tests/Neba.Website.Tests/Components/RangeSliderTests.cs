using Bunit;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Components;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.RangeSlider")]
public sealed class RangeSliderTests : IDisposable
{
    private readonly BunitContext _ctx = new();
    private readonly BunitJSModuleInterop _module;
    private readonly BunitJSModuleInterop _slider;

    public RangeSliderTests()
    {
        _module = _ctx.JSInterop.SetupModule("./Components/RangeSlider.razor.js");
        _slider = _module.SetupModule(invocation => invocation.Identifier == "initialize");
        _slider.Mode = JSRuntimeMode.Loose;
    }

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<RangeSlider> Render(
        decimal? low = null, decimal? high = null, Action<(decimal? Low, decimal? High)>? onChanged = null)
        => _ctx.Render<RangeSlider>(p => p
            .Add(c => c.Label, "Distance")
            .Add(c => c.Min, 28)
            .Add(c => c.Max, 58)
            .Add(c => c.Unit, " ft")
            .Add(c => c.Low, low)
            .Add(c => c.High, high)
            .Add(c => c.OnChanged, onChanged ?? (_ => { })));

    [Fact(DisplayName = "The script should get the starting limits")]
    public void Render_ShouldGiveScriptStartingLimits()
    {
        // Arrange
        // Act
        var cut = Render(low: 35, high: 45);

        // Assert
        var arguments = _module.Invocations["initialize"].ShouldHaveSingleItem().Arguments;
        arguments[2].ShouldBe(35m);
        arguments[3].ShouldBe(45m);
        cut.Find("input.low").GetAttribute("aria-label").ShouldBe("Minimum distance");
        cut.Find("input.high").GetAttribute("aria-label").ShouldBe("Maximum distance");
    }

    [Fact(DisplayName = "A reported change should reach the page")]
    public async Task NotifyRangeChanged_ShouldRaiseOnChanged()
    {
        // Arrange
        (decimal? Low, decimal? High) reported = default;
        var cut = Render(onChanged: range => reported = range);

        // Act
        await cut.InvokeAsync(() => cut.Instance.NotifyRangeChanged(35, null));

        // Assert
        reported.ShouldBe((35m, null));
    }

    [Fact(DisplayName = "New parameter values should be pushed to the script")]
    public void Render_ShouldPushNewValues()
    {
        // Arrange
        var cut = Render(low: 35);

        // Act
        cut.Render(p => p.Add(c => c.Low, (decimal?)null));

        // Assert
        var arguments = _slider.Invocations["set"].ShouldHaveSingleItem().Arguments;
        arguments[0].ShouldBeNull();
        arguments[1].ShouldBeNull();
    }

    [Fact(DisplayName = "A render before the address catches up should push nothing")]
    public async Task Render_ShouldPushNothing_WhenValuesLagBehindTheHandles()
    {
        // Arrange
        var cut = Render();
        await cut.InvokeAsync(() => cut.Instance.NotifyRangeChanged(35, null));

        // Act
        cut.Render(p => p.Add(c => c.Low, (decimal?)null));
        cut.Render(p => p.Add(c => c.Low, 35m));

        // Assert
        _slider.Invocations["set"].ShouldBeEmpty();
    }

    [Fact(DisplayName = "A push after the circuit is gone should be ignored")]
    public void Render_ShouldNotThrow_WhenCircuitIsGone()
    {
        // Arrange
        _slider.SetupVoid("set", _ => true).SetException(new JSDisconnectedException("gone"));
        var cut = Render();

        // Act
        var push = () => cut.Render(p => p.Add(c => c.Low, 35m));

        // Assert
        push.ShouldNotThrow();
        _slider.Invocations["set"].ShouldHaveSingleItem();
    }

    // Holds initialize open, so a test can act while the script is still starting.
    // Moq hands each ValueTask to its one caller, and mock setups describe JS calls without making one.
#pragma warning disable CA2012, BL0016
    private (Mock<IJSObjectReference> Slider, TaskCompletionSource<IJSObjectReference> Start) HoldStart()
    {
        var start = new TaskCompletionSource<IJSObjectReference>();
        var slider = new Mock<IJSObjectReference>(MockBehavior.Strict);
        slider.Setup(x => x.InvokeAsync<IJSVoidResult>(It.IsAny<string>(), It.IsAny<object?[]?>()))
            .Returns(ValueTask.FromResult<IJSVoidResult>(null!));
        slider.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var module = new Mock<IJSObjectReference>(MockBehavior.Strict);
        module.Setup(x => x.InvokeAsync<IJSObjectReference>("initialize", It.IsAny<object?[]?>()))
            .Returns(new ValueTask<IJSObjectReference>(start.Task));
        module.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var runtime = new Mock<IJSRuntime>(MockBehavior.Strict);
        runtime.Setup(x => x.InvokeAsync<IJSObjectReference>("import", It.IsAny<object?[]?>()))
            .Returns(ValueTask.FromResult(module.Object));
        _ctx.Services.AddSingleton(runtime.Object);

        return (slider, start);
    }
#pragma warning restore CA2012, BL0016

    [Fact(DisplayName = "A value that arrives while the script starts should still be pushed")]
    public async Task Render_ShouldPushValue_ThatArrivedDuringStart()
    {
        // Arrange
        var (slider, start) = HoldStart();
        var cut = Render();
        cut.Render(p => p.Add(c => c.Low, 35m));

        // Act
        await cut.InvokeAsync(() => start.SetResult(slider.Object));

        // Assert
#pragma warning disable BL0016 // A mock verification, not a JS call.
        await cut.WaitForAssertionAsync(() => slider.Verify(
            x => x.InvokeAsync<IJSVoidResult>("set", It.Is<object?[]?>(args => (decimal?)args![0] == 35m)), Times.Once));
#pragma warning restore BL0016
    }

    [Fact(DisplayName = "A slider that finishes starting after the page is left should be released")]
    public async Task Dispose_ShouldReleaseSlider_ThatStartedLate()
    {
        // Arrange
        var (slider, start) = HoldStart();
        var cut = Render();
        await cut.InvokeAsync(async () => await cut.Instance.DisposeAsync());

        // Act
        await cut.InvokeAsync(() => start.SetResult(slider.Object));

        // Assert
        await cut.WaitForAssertionAsync(() => slider.Verify(x => x.DisposeAsync(), Times.Once));
    }
}