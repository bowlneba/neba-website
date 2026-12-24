using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.Website.Tests.Tournaments.Portal.Lanes;

[UnitTest]
[Component("Website.Tournaments.Portal.LaneAssignmentsPage")]
public sealed class LanePairViewModelTests
{
    [Theory(DisplayName = "The count should say how full the pair is")]
    [InlineData(3, 5, "3 of 5", false, TestDisplayName = "Room left")]
    [InlineData(5, 5, "5 of 5", false, TestDisplayName = "Full")]
    [InlineData(6, 5, "6 of 5, over the limit", true, TestDisplayName = "Over")]
    [InlineData(3, null, "3 bowlers", false, TestDisplayName = "Most not known")]
    [InlineData(1, null, "1 bowler", false, TestDisplayName = "One, most not known")]
    public void CountText_ShouldSayHowFull(int bowlers, int? most, string expected, bool isOver)
    {
        // Arrange

        // Act
        var pair = LanePairViewModelFactory.Create(
            maxBowlers: most, hasMax: most is not null, bowlers: RegistrationViewModelFactory.Bogus(bowlers, 3731));

        // Assert
        pair.CountText.ShouldBe(expected);
        pair.IsOver.ShouldBe(isOver);
    }

    [Theory(DisplayName = "A search should match every word, whatever the case or apostrophe")]
    [InlineData("o'br dan", true, TestDisplayName = "Both words")]
    [InlineData("dan smith", false, TestDisplayName = "One word missing")]
    [InlineData("", false, TestDisplayName = "Nothing typed")]
    public void Matches_ShouldNeedEveryWord(string search, bool expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(search);
        var bowler = RegistrationViewModelFactory.Create(bowlerName: "Dana O’Brien");

        // Act
        var result = bowler.Matches(search.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        // Assert
        result.ShouldBe(expected);
    }
}
