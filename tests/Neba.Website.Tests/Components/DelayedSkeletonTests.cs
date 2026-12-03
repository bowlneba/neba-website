using Bunit;

using Microsoft.AspNetCore.Components;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Components;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.DelayedSkeleton")]
public sealed class DelayedSkeletonTests : IDisposable
{
    // Long enough that a test never reaches it.
    private const int Never = 60_000;

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Fact(DisplayName = "Content should show when nothing is loading")]
    public void Render_ShouldShowContent_WhenNotLoading()
    {
        // Arrange
        // Act
        var cut = Render(isLoading: false, delayMs: 0, minimumDisplayMs: 0);

        // Assert
        cut.Find("p").TextContent.ShouldBe("Content");
        cut.FindAll("[role=status]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Neither content nor skeleton should show during the delay")]
    public void Render_ShouldShowNothing_WhenLoadingWithinTheDelay()
    {
        // Arrange
        // Act
        var cut = Render(isLoading: true, delayMs: Never, minimumDisplayMs: 0);

        // Assert
        cut.Markup.Trim().ShouldBeEmpty();
    }

    [Fact(DisplayName = "A load longer than the delay should show the skeleton, named for screen readers")]
    public void Render_ShouldShowSkeleton_WhenLoadingOutlastsTheDelay()
    {
        // Arrange
        // Act
        var cut = Render(isLoading: true, delayMs: 10, minimumDisplayMs: 0);

        // Assert
        cut.WaitForAssertion(() => cut.Find("[role=status]").GetAttribute("aria-label").ShouldBe("Loading rows"));
        cut.Find("[role=status]").GetAttribute("aria-busy").ShouldBe("true");
    }

    [Fact(DisplayName = "A shown skeleton should stay for its minimum time after the load ends")]
    public void Finish_ShouldKeepSkeleton_WhenMinimumTimeHasNotPassed()
    {
        // Arrange
        var cut = Render(isLoading: true, delayMs: 0, minimumDisplayMs: Never);

        // Act
        cut.Render(parameters => parameters.Add(p => p.IsLoading, false));

        // Assert
        cut.FindAll("[role=status]").Count.ShouldBe(1);
        cut.FindAll("p").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Content should replace the skeleton once the minimum time has passed")]
    public void Finish_ShouldShowContent_WhenMinimumTimeHasPassed()
    {
        // Arrange
        var cut = Render(isLoading: true, delayMs: 0, minimumDisplayMs: 10);

        // Act
        cut.Render(parameters => parameters.Add(p => p.IsLoading, false));

        // Assert
        cut.WaitForAssertion(() => cut.Find("p").TextContent.ShouldBe("Content"));
        cut.FindAll("[role=status]").ShouldBeEmpty();
    }

    [Fact(DisplayName = "A load that ends just as the delay runs out should not leave the skeleton up")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Major Code Smell", "S2925:\"Thread.Sleep\" should not be used in tests",
        Justification = "Holding the renderer's thread is how the delay's continuation is queued behind the end of the load.")]
    public async Task Finish_ShouldShowContent_WhenDelayHasElapsedButNotYetRun()
    {
        // Arrange
        var cut = Render(isLoading: true, delayMs: 20, minimumDisplayMs: 0);

        // Act
        await cut.InvokeAsync(() =>
        {
#pragma warning disable CA1849 // Blocking the renderer is the point.
            Thread.Sleep(300);
#pragma warning restore CA1849
            return cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
                new Dictionary<string, object?> { [nameof(DelayedSkeleton.IsLoading)] = false }));
        });
        await cut.InvokeAsync(Task.Yield);

        // Assert
        cut.FindAll("[role=status]").ShouldBeEmpty();
        cut.Find("p").TextContent.ShouldBe("Content");
    }

    private IRenderedComponent<DelayedSkeleton> Render(bool isLoading, int delayMs, int minimumDisplayMs)
        => _ctx.Render<DelayedSkeleton>(parameters => parameters
            .Add(p => p.IsLoading, isLoading)
            .Add(p => p.Label, "Loading rows")
            .Add(p => p.DelayMs, delayMs)
            .Add(p => p.MinimumDisplayMs, minimumDisplayMs)
            .Add(p => p.Skeleton, (RenderFragment)(builder => builder.AddMarkupContent(0, "<span>…</span>")))
            .Add(p => p.ChildContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<p>Content</p>"))));
}
