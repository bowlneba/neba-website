using Neba.Api.Contacts.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Contacts.Domain;

[UnitTest]
[Component("Contact.Address")]
public sealed class AddressInRegionTests
{
    [Fact(DisplayName = "CreateInRegion should create a trimmed US address and drop a blank unit")]
    public void CreateInRegion_ShouldCreateTrimmedUsAddress()
    {
        // Arrange

        // Act
        var result = Address.CreateInRegion(" 123 Main St ", "  ", " Hartford ", Country.UnitedStates, "CT", " 06103 ");

        // Assert
        result.Value.ShouldBe(AddressFactory.CreateUsAddress());
    }

    [Fact(DisplayName = "CreateInRegion should create a Canadian address with coordinates")]
    public void CreateInRegion_ShouldCreateCanadianAddress()
    {
        // Arrange

        // Act
        var result = Address.CreateInRegion(
            AddressFactory.ValidStreet, AddressFactory.ValidUnit, AddressFactory.ValidCity, Country.Canada,
            AddressFactory.ValidCanadianProvince.Value, AddressFactory.ValidPostalCode, AddressFactory.ValidCoordinates);

        // Assert
        result.Value.ShouldBe(AddressFactory.CreateCanadianAddress(
            unit: AddressFactory.ValidUnit, coordinates: AddressFactory.ValidCoordinates));
    }

    [Theory(DisplayName = "CreateInRegion should refuse a region that does not belong to the country")]
    [InlineData("US", "ON", TestDisplayName = "Province in the US")]
    [InlineData("CA", "CT", TestDisplayName = "State in Canada")]
    public void CreateInRegion_ShouldFail_WhenRegionIsNotInCountry(string country, string region)
    {
        // Arrange

        // Act
        var result = Address.CreateInRegion("123 Main St", null, "Hartford", Country.FromValue(country), region, "06103");

        // Assert
        result.FirstError.ShouldBe(AddressErrors.InvalidRegion);
    }

    [Fact(DisplayName = "HasSameText should ignore case, outer spaces and coordinates")]
    public void HasSameText_ShouldBeTrue_WhenOnlyCaseSpacesAndCoordinatesDiffer()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var other = AddressFactory.CreateUsAddress() with { Street = " 123 MAIN ST ", Unit = " " };

        // Act
        var result = address.HasSameText(other);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact(DisplayName = "HasSameText should be false when the unit differs")]
    public void HasSameText_ShouldBeFalse_WhenUnitDiffers()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress();

        // Act
        var result = address.HasSameText(AddressFactory.CreateUsAddress(unit: AddressFactory.ValidUnit));

        // Assert
        result.ShouldBeFalse();
    }
}
