using Neba.Api.Contacts.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Tests.Management.AddressChecking;

[UnitTest]
[Component("Website.Management.AddressChecking")]
public sealed class AddressFormModelTests
{
    [Fact(DisplayName = "A form filled from a bowler should hold the bowler's address")]
    public void From_ShouldCopyAddress_WhenBowlerHasOne()
    {
        // Arrange
        var bowler = BowlerAddressResponseFactory.Create(unit: "Apt 2", country: Country.Canada, region: "ON");

        // Act
        var model = AddressFormModel.From(bowler);

        // Assert
        model.Street.ShouldBe(bowler.Street);
        model.Unit.ShouldBe("Apt 2");
        model.City.ShouldBe(bowler.City);
        model.Country.ShouldBe(AddressFormModel.Canada);
        model.Region.ShouldBe("ON");
        model.PostalCode.ShouldBe(bowler.PostalCode);
    }

    [Fact(DisplayName = "A form filled from a bowler with no address should be blank and in the United States")]
    public void From_ShouldBeBlankInUnitedStates_WhenBowlerHasNoAddress()
    {
        // Arrange
        var bowler = BowlerAddressResponseFactory.Create() with
        {
            Street = null,
            Unit = null,
            City = null,
            Region = null,
            Country = null,
            PostalCode = null,
        };

        // Act
        var model = AddressFormModel.From(bowler);

        // Assert
        model.Matches(new AddressFormModel()).ShouldBeTrue();
        model.Country.ShouldBe(AddressFormModel.UnitedStates);
    }

    [Fact(DisplayName = "A form filled from a bowling center should hold its address, in the United States")]
    public void From_ShouldCopyAddress_WhenGivenBowlingCenter()
    {
        // Arrange
        var center = BowlingCenterRecordResponseFactory.Create();

        // Act
        var model = AddressFormModel.From(center);

        // Assert
        model.Street.ShouldBe(center.Street);
        model.Unit.ShouldBe(center.Unit ?? string.Empty);
        model.City.ShouldBe(center.City);
        model.Country.ShouldBe(AddressFormModel.UnitedStates);
        model.Region.ShouldBe(center.Region);
        model.PostalCode.ShouldBe(center.PostalCode);
    }

    [Theory(DisplayName = "Exact matching should see case and outer spaces that the address comparison ignores")]
    [InlineData("12 Main St", true, true, TestDisplayName = "The same text")]
    [InlineData(" 12 MAIN ST ", false, true, TestDisplayName = "Case and outer spaces")]
    [InlineData("13 Main St", false, false, TestDisplayName = "Another number")]
    public void Matches_ShouldBeStricter_ThanSameAddressText(string street, bool exact, bool sameAddress)
    {
        // Arrange
        var loaded = AddressFormModelFactory.Create(street: "12 Main St");
        var edited = loaded.Copy();
        edited.Street = street;

        // Act
        var matches = edited.Matches(loaded);
        var same = edited.HasSameAddressText(loaded);

        // Assert
        matches.ShouldBe(exact);
        same.ShouldBe(sameAddress);
    }

    [Theory(DisplayName = "A lookup should need a street, a region, and a city or postal code")]
    [InlineData("", "MA", "Woburn", "", "Street", TestDisplayName = "No street")]
    [InlineData("12 Main St", "", "Woburn", "", "Region", TestDisplayName = "No region")]
    [InlineData("12 Main St", "MA", "", "", "City", TestDisplayName = "No city or postal code")]
    [InlineData("12 Main St", "MA", "Woburn", "", "", TestDisplayName = "City alone")]
    [InlineData("12 Main St", "MA", "", "01801", "", TestDisplayName = "Postal code alone")]
    public void ValidateForLookUp_ShouldNameMissingFields_WhenAddressIsShort(
        string street, string region, string city, string postalCode, string expected)
    {
        // Arrange
        var model = AddressFormModelFactory.Create(street: street, region: region, city: city, postalCode: postalCode);

        // Act
        var errors = model.ValidateForLookUp();

        // Assert
        string.Join(',', errors.Select(error => error.FieldName)).ShouldBe(expected);
    }

    [Fact(DisplayName = "Keeping typed text should need the street, city, region and postal code")]
    public void ValidateForKeepTyped_ShouldNameEveryMissingField_WhenFormIsBlank()
    {
        // Arrange
        var model = new AddressFormModel();

        // Act
        var errors = model.ValidateForKeepTyped();

        // Assert
        errors.Select(error => error.FieldName).ShouldBe(["Street", "City", "Region", "PostalCode"]);
    }

    [Fact(DisplayName = "A lookup request should trim the text and leave out blank optional fields")]
    public void ToLookUpRequest_ShouldTrimAndNullBlanks_WhenOptionalFieldsAreBlank()
    {
        // Arrange
        var model = AddressFormModelFactory.Create(street: " 12 Main St ", unit: "  ", city: " ", postalCode: " 01801 ");

        // Act
        var request = model.ToLookUpRequest();

        // Assert
        request.Street.ShouldBe("12 Main St");
        request.Unit.ShouldBeNull();
        request.City.ShouldBeNull();
        request.PostalCode.ShouldBe("01801");
        request.Region.ShouldBe(model.Region);
        request.Country.ShouldBe(model.Country);
    }

    [Fact(DisplayName = "The typed address should be trimmed, and the unit trimmed apart from it")]
    public void ToTypedInput_ShouldTrimText_WhenPadded()
    {
        // Arrange
        var model = AddressFormModelFactory.Create(street: " 12 Main St ", unit: " Apt 2 ", city: " Woburn ", postalCode: " 01801 ");

        // Act
        var typed = model.ToTypedInput();

        // Assert
        typed.Street.ShouldBe("12 Main St");
        typed.City.ShouldBe("Woburn");
        typed.PostalCode.ShouldBe("01801");
        model.UnitOrNull.ShouldBe("Apt 2");
    }
}
