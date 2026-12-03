using Neba.Api.Contacts.Domain;
using Neba.Api.Geography;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyAddressWriteRowTests
{
    [Fact(DisplayName = "The values to write should join the unit to the street and round the coordinates")]
    public void FromAddress_ShouldJoinUnitAndRoundCoordinates()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(unit: "Apt 4B", coordinates: Coordinates.Create(41.763705, -72.685095).Value);

        // Act
        var result = LegacyAddressWriteRow.FromAddress(address);

        // Assert
        result.ShouldBe(LegacyAddressWriteRowFactory.Create(
            street: "123 Main St Apt 4B", latitude: 41.76371m, longitude: -72.68510m));
    }

    [Fact(DisplayName = "An address without coordinates should not be sent")]
    public void FromAddress_ShouldReturnNull_WhenUnverified()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress();

        // Act
        var result = LegacyAddressWriteRow.FromAddress(address);

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "A Canadian address should not be sent")]
    public void FromAddress_ShouldReturnNull_WhenCanadian()
    {
        // Arrange
        var address = AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates);

        // Act
        var result = LegacyAddressWriteRow.FromAddress(address);

        // Assert
        result.ShouldBeNull();
    }

    [Theory(DisplayName = "A street or city longer than the Software's column should not fit")]
    [InlineData(50, 50, true, TestDisplayName = "Both exactly full")]
    [InlineData(51, 50, false, TestDisplayName = "Long street")]
    [InlineData(50, 51, false, TestDisplayName = "Long city")]
    public void FitsSoftwareColumns_ShouldCheckStreetAndCity(int streetLength, int cityLength, bool fits)
    {
        // Arrange
        var row = LegacyAddressWriteRowFactory.Create(street: new string('S', streetLength), city: new string('C', cityLength));

        // Act
        var result = row.FitsSoftwareColumns;

        // Assert
        result.ShouldBe(fits);
    }

    [Theory(DisplayName = "The Software should hold the address only with the same text, coordinates and verified mark")]
    [InlineData("Same", true, TestDisplayName = "All the same")]
    [InlineData("Case", true, TestDisplayName = "Text differing in case only")]
    [InlineData("Street", false, TestDisplayName = "Other street")]
    [InlineData("Latitude", false, TestDisplayName = "Other latitude")]
    [InlineData("Longitude", false, TestDisplayName = "No longitude")]
    [InlineData("Unverified", false, TestDisplayName = "Not marked verified")]
    public void IsHeldBy_ShouldCompareTextCoordinatesAndMark(string difference, bool held)
    {
        // Arrange
        var row = LegacySoftwareAddressRowFactory.Create();
        row = difference switch
        {
            "Case" => row with { Street = row.Street.ToUpperInvariant() },
            "Street" => row with { Street = "9 Elsewhere Ave" },
            "Latitude" => row with { Latitude = 1m },
            "Longitude" => row with { Longitude = null },
            "Unverified" => row with { Verified = false },
            _ => row
        };

        // Act
        var result = LegacyAddressWriteRowFactory.Create().IsHeldBy(row);

        // Assert
        result.ShouldBe(held);
    }
}
