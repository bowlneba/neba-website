using Neba.TestFactory.Attributes;
using Neba.Website.Server.LiveUpdates;

namespace Neba.Website.Tests.LiveUpdates;

[UnitTest]
[Component("Website.LiveUpdates")]
public sealed class DetachedTaskTests
{
    [Fact(DisplayName = "Detached work should not carry the caller's context")]
    public async Task StartAsync_ShouldNotCarryTheCallersContext()
    {
        // Arrange
        var visitor = new AsyncLocal<string?> { Value = "a visitor" };
        string? seen = "not run";

        // Act
        await DetachedTask.StartAsync(() =>
        {
            seen = visitor.Value;
            return Task.CompletedTask;
        });

        // Assert
        seen.ShouldBeNull();
        visitor.Value.ShouldBe("a visitor");
    }
}