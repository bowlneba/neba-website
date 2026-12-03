using Neba.Api.Contacts.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerDeceasedTests
{
    [Fact(DisplayName = "MarkDeceased should set IsDeceased")]
    public void MarkDeceased_ShouldSetIsDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.IsDeceased.ShouldBeTrue();
    }

    [Fact(DisplayName = "MarkDeceased should clear the email")]
    public void MarkDeceased_ShouldClearEmail()
    {
        // Arrange
        var bowler = BowlerFactory.Create(emailAddress: EmailAddressFactory.Create());

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.EmailAddress.ShouldBeNull();
    }

    [Fact(DisplayName = "MarkDeceased should keep only the region and country of a US address and clear the coordinates")]
    public void MarkDeceased_ShouldReduceUsAddressToRegion()
    {
        // Arrange
        var address = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var bowler = BowlerFactory.Create(address: address);

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Region.ShouldBe(address.Region);
        bowler.Address.Country.ShouldBe(Country.UnitedStates);
        bowler.Address.Street.ShouldBeEmpty();
        bowler.Address.City.ShouldBeEmpty();
        bowler.Address.PostalCode.ShouldBeEmpty();
        bowler.Address.Coordinates.ShouldBeNull();
    }

    [Fact(DisplayName = "MarkDeceased should keep only the province and Canada for a Canadian address")]
    public void MarkDeceased_ShouldReduceCanadianAddressToProvince()
    {
        // Arrange
        var address = AddressFactory.CreateCanadianAddress();
        var bowler = BowlerFactory.Create(address: address);

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Region.ShouldBe(address.Region);
        bowler.Address.Country.ShouldBe(Country.Canada);
        bowler.Address.Street.ShouldBeEmpty();
    }

    [Fact(DisplayName = "MarkDeceased should leave a missing address null")]
    public void MarkDeceased_ShouldLeaveMissingAddressNull()
    {
        // Arrange
        var bowler = BowlerFactory.Create(address: null);

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.Address.ShouldBeNull();
    }

    [Fact(DisplayName = "MarkDeceased should clear LegacyAddressText")]
    public void MarkDeceased_ShouldClearLegacyAddressText()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyAddressText: "1 MAIN ST, HARTFORD, CT 06103");

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.LegacyAddressText.ShouldBeNull();
    }

    [Fact(DisplayName = "MarkDeceased should keep the date of birth")]
    public void MarkDeceased_ShouldKeepDateOfBirth()
    {
        // Arrange
        var bowler = BowlerFactory.Create(dateOfBirth: new DateOnly(1950, 3, 4));

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.DateOfBirth.ShouldBe(new DateOnly(1950, 3, 4));
    }

    [Fact(DisplayName = "MarkDeceased should change nothing when the bowler is already deceased")]
    public void MarkDeceased_ShouldChangeNothing_WhenAlreadyDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(address: AddressFactory.CreateUsAddress(), isDeceased: true);
        var address = bowler.Address;

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.IsDeceased.ShouldBeTrue();
        bowler.Address.ShouldBe(address);
        bowler.LegacyAddressText.ShouldBeNull();
        bowler.EmailAddress.ShouldBeNull();
    }

    [Fact(DisplayName = "ChangeAddress should keep only the region and country for a deceased bowler")]
    public void ChangeAddress_ShouldKeepRegionOnly_WhenDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);
        var address = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);

        // Act
        bowler.ChangeAddress(address);

        // Assert
        bowler.Address.ShouldBe(address.ToRegionOnly());
    }

    [Fact(DisplayName = "ChangeEmailAddress should do nothing for a deceased bowler")]
    public void ChangeEmailAddress_ShouldDoNothing_WhenDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        bowler.ChangeEmailAddress(EmailAddressFactory.Create());

        // Assert
        bowler.EmailAddress.ShouldBeNull();
    }

    [Fact(DisplayName = "ChangeLegacyAddressText should do nothing for a deceased bowler")]
    public void ChangeLegacyAddressText_ShouldDoNothing_WhenDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        bowler.ChangeLegacyAddressText("123 MAIN ST");

        // Assert
        bowler.LegacyAddressText.ShouldBeNull();
    }

    [Fact(DisplayName = "MarkDeceased should clear the mark, the send status and the replaced software text")]
    public void MarkDeceased_ShouldClearVerificationAndSendState()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            addressCannotBeVerified: true, softwarePreviousAddressText: "OLD TEXT");
        bowler.MarkSoftwareSendFailed(BowlerFactory.ValidSoftwareAddressStatusAt);

        // Act
        bowler.MarkDeceased();

        // Assert
        bowler.AddressCannotBeVerified.ShouldBeFalse();
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
        bowler.SoftwarePreviousAddressText.ShouldBeNull();
    }
}
