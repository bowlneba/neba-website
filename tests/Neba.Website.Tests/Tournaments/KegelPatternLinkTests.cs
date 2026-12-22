using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments.OilPatterns")]
public sealed class KegelPatternLinkTests
{
    [Theory(DisplayName = "An ID or a library link should be read")]
    [InlineData("fec2cae3-d052-ec11-8c62-000d3a5afd36", TestDisplayName = "ID")]
    [InlineData(" FEC2CAE3-D052-EC11-8C62-000D3A5AFD36 ", TestDisplayName = "ID with spaces and capitals")]
    [InlineData("https://patternlibrary.kegel.net/pattern/fec2cae3-d052-ec11-8c62-000d3a5afd36", TestDisplayName = "link")]
    [InlineData("https://patternlibrary.kegel.net/pattern/fec2cae3-d052-ec11-8c62-000d3a5afd36/", TestDisplayName = "link with a slash")]
    public void TryReadId_ShouldReadId(string text)
    {
        // Arrange

        // Act
        var read = KegelPatternLink.TryReadId(text, out var kegelId);

        // Assert
        read.ShouldBeTrue();
        kegelId.ShouldBe(new Guid("fec2cae3-d052-ec11-8c62-000d3a5afd36"));
    }

    [Theory(DisplayName = "Other text should be refused")]
    [InlineData("", TestDisplayName = "empty")]
    [InlineData("typhoon", TestDisplayName = "a name")]
    [InlineData("00000000-0000-0000-0000-000000000000", TestDisplayName = "empty ID")]
    [InlineData("https://patternlibrary.kegel.net/search/fec2cae3-d052-ec11-8c62-000d3a5afd36", TestDisplayName = "another page")]
    [InlineData("https://example.com/pattern/fec2cae3-d052-ec11-8c62-000d3a5afd36", TestDisplayName = "another site")]
    public void TryReadId_ShouldRefuse(string text)
    {
        // Arrange

        // Act
        var read = KegelPatternLink.TryReadId(text, out _);

        // Assert
        read.ShouldBeFalse();
    }
}
