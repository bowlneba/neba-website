using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Tests.Tournaments;

[UnitTest]
[Component("Website.Tournaments.SidePrizeFundText")]
public sealed class SidePrizeFundTextTests
{
    [Theory(DisplayName = "Money should show cents only when there are some")]
    [InlineData(100, "$100", TestDisplayName = "Whole")]
    [InlineData(100.5, "$100.50", TestDisplayName = "Half")]
    [InlineData(1300, "$1,300", TestDisplayName = "Thousands")]
    public void Money_ShouldFormat(double amount, string expected)
    {
        // Arrange
        // Act
        var text = SidePrizeFundText.Money((decimal)amount);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "Who can win should join the gender and the ages")]
    [InlineData(null, 17, null, "Under 18", TestDisplayName = "Youth")]
    [InlineData(50, null, "Female", "Women, 50 and over", TestDisplayName = "Senior women")]
    [InlineData(13, 17, "Male", "Men, 13 to 17", TestDisplayName = "Range")]
    [InlineData(null, null, "Female", "Women", TestDisplayName = "Gender only")]
    [InlineData(null, null, null, "Anyone", TestDisplayName = "No rule")]
    public void WhoCanWin_ShouldWord(int? minimum, int? maximum, string? gender, string expected)
    {
        // Arrange
        // Act
        var text = SidePrizeFundText.WhoCanWin(minimum, maximum, gender);

        // Assert
        text.ShouldBe(expected);
    }

    [Theory(DisplayName = "The sentence should count the oldest age on the first day and the youngest on the last")]
    [InlineData(null, 17, null, "For bowlers under 18 on October 17.", TestDisplayName = "Maximum")]
    [InlineData(50, null, "Female", "For women 50 and over on October 18.", TestDisplayName = "Minimum")]
    [InlineData(13, 17, "Male", "For men at least 13 on October 18 and no older than 17 on October 17.", TestDisplayName = "Range")]
    [InlineData(null, null, "Female", "For women.", TestDisplayName = "Gender only")]
    public void Sentence_ShouldWord(int? minimum, int? maximum, string? gender, string expected)
    {
        // Arrange
        var start = new DateOnly(2026, 10, 17);

        // Act
        var text = SidePrizeFundText.Sentence(minimum, maximum, gender, start, start.AddDays(1));

        // Assert
        text.ShouldBe(expected);
    }
}
