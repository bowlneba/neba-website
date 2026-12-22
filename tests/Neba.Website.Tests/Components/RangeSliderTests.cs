using Bunit;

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
}
