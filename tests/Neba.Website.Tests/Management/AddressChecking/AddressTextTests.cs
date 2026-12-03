using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Tests.Management.AddressChecking;

[UnitTest]
[Component("Website.Management.AddressChecking")]
public sealed class AddressTextTests
{
    [Theory(DisplayName = "An address on one line should hold only the parts it has")]
    [InlineData("12 Main St", "Apt 2", "Woburn", "MA", "018011234", "12 Main St Apt 2, Woburn, MA 01801-1234", TestDisplayName = "Every part")]
    [InlineData("12 Main St", null, null, "MA", null, "12 Main St, MA", TestDisplayName = "Street and region")]
    [InlineData("1 King St", null, "Toronto", "ON", "M5V2T6", "1 King St, Toronto, ON M5V 2T6", TestDisplayName = "Canada")]
    [InlineData(null, "Apt 2", "Woburn", "MA", "01801", "None on file", TestDisplayName = "No street")]
    public void OneLine_ShouldJoinPresentParts_WhenSomeAreMissing(
        string? street, string? unit, string? city, string? region, string? postalCode, string expected)
    {
        // Arrange
        // Act
        var line = AddressText.OneLine(street, unit, city, region, postalCode);

        // Assert
        line.ShouldBe(expected);
    }

    [Theory(DisplayName = "A typed unit marker missing from the match's street should be seen, whole words only")]
    [InlineData("12 Main St Apt 2", "12 Main St", true, TestDisplayName = "Apt")]
    [InlineData("12 Main St UNIT 2", "12 Main St", true, TestDisplayName = "Unit, any case")]
    [InlineData("12 Main St #2", "12 Main St", true, TestDisplayName = "Number sign")]
    [InlineData("12 Main St, Suite 2", "12 Main St", true, TestDisplayName = "Suite after a comma")]
    [InlineData("12 Main St Bldg. 2", "12 Main St", true, TestDisplayName = "Bldg with a period")]
    [InlineData("12 Main St Lot 2", "12 Main St", true, TestDisplayName = "Lot")]
    [InlineData("12 Main St apt. 2", "12 Main St APT 2", false, TestDisplayName = "The match has it too")]
    [InlineData("12 Lotus St", "12 Lotus St", false, TestDisplayName = "Lotus is not Lot")]
    [InlineData("4 Unity Way", "4 Unity Way", false, TestDisplayName = "Unity is not Unit")]
    [InlineData("12 Lotus St", "12 Main St", false, TestDisplayName = "No marker typed")]
    public void IsMissingFromMatch_ShouldFindLostMarkers_WhenTypedStreetHasOne(string typed, string match, bool expected)
    {
        // Arrange
        // Act
        var missing = UnitMarkers.IsMissingFromMatch(typed, match);

        // Assert
        missing.ShouldBe(expected);
    }
}
