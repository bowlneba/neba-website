using Neba.Api.Database;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Database;

[UnitTest]
[Component("Database")]
public sealed class LikePatternTests
{
    [Theory(DisplayName = "Contains should trim the text and let wildcards match themselves")]
    [InlineData("  Pell ", "%Pell%", TestDisplayName = "Trimmed")]
    [InlineData("50%", "%50\\%%", TestDisplayName = "Percent")]
    [InlineData("a_b", "%a\\_b%", TestDisplayName = "Underscore")]
    [InlineData("a\\b", "%a\\\\b%", TestDisplayName = "Backslash")]
    [InlineData("\\%", "%\\\\\\%%", TestDisplayName = "Backslash then percent")]
    public void Contains_ShouldEscape(string text, string expected)
    {
        // Arrange

        // Act
        var pattern = LikePattern.Contains(text);

        // Assert
        pattern.ShouldBe(expected);
    }
}
