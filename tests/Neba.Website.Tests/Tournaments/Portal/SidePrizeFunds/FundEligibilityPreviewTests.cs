using Neba.TestFactory.Attributes;
using Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;

namespace Neba.Website.Tests.Tournaments.Portal.SidePrizeFunds;

[UnitTest]
[Component("Website.Tournaments.Portal.FundEligibilityPreview")]
public sealed class FundEligibilityPreviewTests
{
    [Theory(DisplayName = "The preview should split ages at each limit and say who can win")]
    [InlineData(null, 17, "", "Anyone, under 18:True|Anyone, 18 and over:False", TestDisplayName = "Youth")]
    [InlineData(50, null, "", "Anyone, under 50:False|Anyone, 50 and over:True", TestDisplayName = "Senior")]
    [InlineData(13, 17, "", "Anyone, under 13:False|Anyone, 13 to 17:True|Anyone, 18 and over:False", TestDisplayName = "Range")]
    [InlineData(null, null, "F", "Women, any age:True|Men, any age:False", TestDisplayName = "Women")]
    [InlineData(null, null, "", "Anyone, any age:True", TestDisplayName = "No rule")]
    public void For_ShouldListBands(int? minimum, int? maximum, string gender, string expected)
    {
        // Arrange
        // Act
        var rows = FundEligibilityPreview.For(minimum, maximum, gender);

        // Assert
        string.Join('|', rows.Select(row => $"{row.Who}:{row.CanWin}")).ShouldBe(expected);
    }
}
