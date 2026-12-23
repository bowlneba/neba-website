using Bunit;

using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Seasons.OilPatterns;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class LaneStripTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    [Theory(DisplayName = "The strip should fill in proportion to a 60 foot lane, and never past it")]
    [InlineData(30, "width:50%", TestDisplayName = "Half")]
    [InlineData(60, "width:100%", TestDisplayName = "Full")]
    [InlineData(70, "width:100%", TestDisplayName = "Capped")]
    public void Render_ShouldFillByLength(int length, string width)
    {
        // Arrange

        // Act
        var cut = _ctx.Render<LaneStrip>(p => p.Add(c => c.Length, length));

        // Assert
        cut.Markup.ShouldContain(width);
    }
}