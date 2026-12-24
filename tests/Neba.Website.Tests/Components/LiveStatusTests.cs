using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Components;
using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Tests.Components;

[UnitTest]
[Component("Website.Components.LiveStatus")]
public sealed class LiveStatusTests : IDisposable
{
    private const string LiveText = "Live: lane changes show here as they happen.";

    // 2:42 PM UTC in January is 9:42 AM Eastern.
    private static readonly DateTimeOffset LastRead = new(2027, 1, 9, 14, 42, 0, TimeSpan.Zero);

    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private IRenderedComponent<LiveStatus> Render(LiveState state, string? updatedText = null)
        => _ctx.Render<LiveStatus>(parameters => parameters
            .Add(c => c.State, state)
            .Add(c => c.LiveText, LiveText)
            .Add(c => c.UpdatedText, updatedText)
            .Add(c => c.LastUpdatedAt, LastRead));

    [Theory(DisplayName = "Each state should have its own text")]
    [InlineData(LiveState.Connecting, "Connecting…", TestDisplayName = "Connecting")]
    [InlineData(LiveState.Live, LiveText, TestDisplayName = "Live")]
    [InlineData(LiveState.Reconnecting, "Reconnecting…", TestDisplayName = "Reconnecting")]
    [InlineData(LiveState.Off, "Live updates are off. Reload the page to see changes.", TestDisplayName = "Off")]
    public void Render_ShouldShowTheStatesText(LiveState state, string expected)
    {
        // Arrange

        // Act
        var cut = Render(state);

        // Assert
        cut.Find("[role=status]").TextContent.ShouldBe(expected);
    }

    [Fact(DisplayName = "What just changed should stand in for the live text")]
    public void Render_ShouldShowUpdatedText_WhenLive()
    {
        // Arrange

        // Act
        var cut = Render(LiveState.Live, "Updated: lanes 5-6");

        // Assert
        cut.Find("[role=status]").TextContent.ShouldBe("Updated: lanes 5-6");
        cut.Markup.ShouldNotContain("Last updated");
    }

    [Theory(DisplayName = "The last read time should show in Eastern time, outside the status")]
    [InlineData(LiveState.Reconnecting, TestDisplayName = "Reconnecting")]
    [InlineData(LiveState.Off, TestDisplayName = "Off")]
    public void Render_ShouldShowLastReadTimeOutsideTheStatus_WhenNotLive(LiveState state)
    {
        // Arrange

        // Act
        var cut = Render(state);

        // Assert
        cut.Markup.ShouldContain("Last updated 9:42 AM.");
        cut.Find("[role=status]").TextContent.ShouldNotContain("Last updated");
    }

    [Fact(DisplayName = "A space should part the status from the last read time")]
    public void Render_ShouldPutASpaceBeforeTheLastReadTime()
    {
        // Arrange

        // Act
        var cut = Render(LiveState.Reconnecting);

        // Assert
        cut.Find(".live-status").TextContent.ShouldContain("Reconnecting… Last updated 9:42 AM.");
    }
}
