using Neba.Api.Contacts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Contacts;

[UnitTest]
[Component("Contacts")]
public sealed class AddressRegionsTests
{
    [Theory(DisplayName = "Only US and CA should be countries")]
    [InlineData("US", true, TestDisplayName = "US")]
    [InlineData("CA", true, TestDisplayName = "Canada")]
    [InlineData("MX", false, TestDisplayName = "Unknown")]
    [InlineData("", false, TestDisplayName = "Empty")]
    [InlineData(null, false, TestDisplayName = "Null")]
    public void IsCountry_ShouldKnowTheTwoCountries(string? country, bool expected)
    {
        // Arrange

        // Act
        var result = AddressRegions.IsCountry(country);

        // Assert
        result.ShouldBe(expected);
    }

    [Theory(DisplayName = "A region should belong to its country")]
    [InlineData("US", "CT", true, TestDisplayName = "State under US")]
    [InlineData("CA", "ON", true, TestDisplayName = "Province under Canada")]
    [InlineData("CA", "CT", false, TestDisplayName = "State under Canada")]
    [InlineData("US", "ON", false, TestDisplayName = "Province under US")]
    [InlineData("US", "ZZ", false, TestDisplayName = "Unknown region")]
    [InlineData("MX", "CT", false, TestDisplayName = "Unknown country")]
    [InlineData(null, "CT", false, TestDisplayName = "Null country")]
    [InlineData("US", null, false, TestDisplayName = "Null region")]
    public void IsRegionOf_ShouldMatchRegionToCountry(string? country, string? region, bool expected)
    {
        // Arrange

        // Act
        var result = AddressRegions.IsRegionOf(country, region);

        // Assert
        result.ShouldBe(expected);
    }
}
