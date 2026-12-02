using Neba.Api.Contacts.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyContactMappingTests
{
    #region Normalize

    [Theory(DisplayName = "Normalize should ignore case and extra spacing")]
    [InlineData("123 main st", "hartford", "ct", "06103")]
    [InlineData("  123   Main   St ", " Hartford ", " CT ", "06103")]
    [InlineData("123 MAIN ST", "HARTFORD", "CT", "06103")]
    public void Normalize_ShouldIgnoreCaseAndSpacing(string street, string city, string state, string zip)
    {
        // Arrange
        var reference = LegacyBowlerRowFactory.Create();
        var row = LegacyBowlerRowFactory.Create(street: street, city: city, state: state, zip: zip);

        // Act
        var result = LegacyContactMapping.Normalize(row);

        // Assert
        result.ShouldBe(LegacyContactMapping.Normalize(reference));
    }

    [Theory(DisplayName = "Normalize should ignore postal punctuation")]
    [InlineData("06103-1234", "061031234")]
    [InlineData("K1A 0B1", "k1a0b1")]
    public void Normalize_ShouldIgnorePostalPunctuation(string first, string second)
    {
        // Arrange
        var a = LegacyBowlerRowFactory.Create(zip: first);
        var b = LegacyBowlerRowFactory.Create(zip: second);

        // Act
        var result = LegacyContactMapping.Normalize(a);

        // Assert
        result.ShouldBe(LegacyContactMapping.Normalize(b));
    }

    [Fact(DisplayName = "Normalize should give the same text for a website street and unit as for the Software's one-line street")]
    public void Normalize_ShouldMatchStreetAndUnitJoined()
    {
        // Arrange
        var address = Address.Create("123 Main St", "Apt 4", "Hartford", UsState.Connecticut, "06103").Value;
        var row = LegacyBowlerRowFactory.Create(street: "123 Main St Apt 4");

        // Act
        var result = LegacyContactMapping.Normalize(address);

        // Assert
        result.ShouldBe(LegacyContactMapping.Normalize(row));
    }

    [Fact(DisplayName = "Normalize should give different text when the street differs")]
    public void Normalize_ShouldDiffer_WhenStreetDiffers()
    {
        // Arrange
        var a = LegacyBowlerRowFactory.Create(street: "123 Main St");
        var b = LegacyBowlerRowFactory.Create(street: "456 Elm St");

        // Act
        var result = LegacyContactMapping.Normalize(a);

        // Assert
        result.ShouldNotBe(LegacyContactMapping.Normalize(b));
    }

    [Fact(DisplayName = "Normalize should give the same text for a row and the address ReadAddress builds from it")]
    public void Normalize_ShouldMatchAddressBuiltFromRow()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(street: " 12  oak st ", zip: "06103-1234");
        var read = LegacyContactMapping.ReadAddress(row);

        // Act
        var result = LegacyContactMapping.Normalize(read.Address!);

        // Assert
        read.Kind.ShouldBe(LegacyAddressKind.Readable);
        result.ShouldBe(read.Text);
    }

    #endregion

    #region ReadAddress

    [Fact(DisplayName = "ReadAddress should read a US row as a United States address with no unit or coordinates")]
    public void ReadAddress_ShouldReadUsRow()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create();

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Readable);
        result.Address.ShouldNotBeNull();
        result.Address.Street.ShouldBe(LegacyBowlerRowFactory.ValidStreet);
        result.Address.Unit.ShouldBeNull();
        result.Address.City.ShouldBe(LegacyBowlerRowFactory.ValidCity);
        result.Address.Region.ShouldBe("CT");
        result.Address.Country.ShouldBe(Country.UnitedStates);
        result.Address.PostalCode.ShouldBe("06103");
        result.Address.Coordinates.ShouldBeNull();
    }

    [Fact(DisplayName = "ReadAddress should read a Canadian row as a Canadian address with the postal code normalized")]
    public void ReadAddress_ShouldReadCanadianRow()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(
            state: LegacyBowlerRowFactory.ValidCanadianState, zip: LegacyBowlerRowFactory.ValidCanadianPostalCode);

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Readable);
        result.Address.ShouldNotBeNull();
        result.Address.Country.ShouldBe(Country.Canada);
        result.Address.Region.ShouldBe("ON");
        result.Address.PostalCode.ShouldBe("K1A0B1");
    }

    [Theory(DisplayName = "ReadAddress should trim padded fields and read the state code regardless of case and padding")]
    [InlineData("ct")]
    [InlineData(" CT ")]
    [InlineData("Ct")]
    public void ReadAddress_ShouldTrimAndReadStateCode(string state)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(street: "  123 Main St  ", city: " Hartford ", state: state, zip: " 06103 ");

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Readable);
        result.Address!.Street.ShouldBe("123 Main St");
        result.Address.City.ShouldBe("Hartford");
        result.Address.Region.ShouldBe("CT");
    }

    [Theory(DisplayName = "ReadAddress should report a stand-in for the ZIP 99999, 999999999 and 99999-9999 and build no address")]
    [InlineData("99999")]
    [InlineData("999999999")]
    [InlineData("99999-9999")]
    public void ReadAddress_ShouldReportStandIn(string zip)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(zip: zip);

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.StandIn);
        result.Address.ShouldBeNull();
    }

    [Fact(DisplayName = "ReadAddress should report a stand-in even when the state cannot be read")]
    public void ReadAddress_ShouldReportStandIn_WhenStateIsUnknown()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(state: "XX", zip: LegacyBowlerRowFactory.StandInZip);

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.StandIn);
    }

    [Theory(DisplayName = "ReadAddress should report unreadable for a state that is not a US state or Canadian province")]
    [InlineData("XX")]
    [InlineData("UK")]
    [InlineData("")]
    public void ReadAddress_ShouldReportUnreadable_WhenStateIsUnknown(string state)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(state: state);

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Unreadable);
        result.Address.ShouldBeNull();
    }

    [Theory(DisplayName = "ReadAddress should report unreadable for a postal code that does not fit the country")]
    [InlineData("CT", "1234")]
    [InlineData("CT", "K1A 0B1")]
    [InlineData("ON", "06103")]
    public void ReadAddress_ShouldReportUnreadable_WhenPostalCodeDoesNotFit(string state, string zip)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(state: state, zip: zip);

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Unreadable);
    }

    [Theory(DisplayName = "ReadAddress should report blank when street, city and ZIP are empty, whitespace or null, with or without a state")]
    [InlineData("", "", "", "CT")]
    [InlineData("  ", " ", "   ", "CT")]
    [InlineData("", "", "", "")]
    [InlineData(null, null, null, "CT")]
    [InlineData(null, null, null, null)]
    public void ReadAddress_ShouldReportBlank(string? street, string? city, string? zip, string? state)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create() with { Street = street, City = city, Zip = zip, State = state };

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Blank);
        result.Address.ShouldBeNull();
        result.Text.ShouldBeNull();
    }

    [Theory(DisplayName = "ReadAddress should report unreadable for a partly blank row")]
    [InlineData("", "Hartford", "06103")]
    [InlineData("123 Main St", "", "06103")]
    [InlineData("123 Main St", "Hartford", "")]
    public void ReadAddress_ShouldReportUnreadable_WhenPartlyBlank(string street, string city, string zip)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(street: street, city: city, zip: zip);

        // Act
        var result = LegacyContactMapping.ReadAddress(row);

        // Assert
        result.Kind.ShouldBe(LegacyAddressKind.Unreadable);
    }

    [Fact(DisplayName = "ReadAddress should return the normalized text for readable, stand-in and unreadable rows, and none for blank")]
    public void ReadAddress_ShouldReturnNormalizedText()
    {
        // Arrange
        var readable = LegacyBowlerRowFactory.Create();
        var standIn = LegacyBowlerRowFactory.Create(zip: LegacyBowlerRowFactory.StandInZip);
        var unreadable = LegacyBowlerRowFactory.Create(state: "XX");
        var blank = LegacyBowlerRowFactory.CreateBlankContact();

        // Act
        var results = new[]
        {
            LegacyContactMapping.ReadAddress(readable),
            LegacyContactMapping.ReadAddress(standIn),
            LegacyContactMapping.ReadAddress(unreadable)
        };

        // Assert
        results[0].Text.ShouldBe("123 MAIN ST, HARTFORD, CT 06103");
        results[1].Text.ShouldBe("123 MAIN ST, HARTFORD, CT 99999");
        results[2].Text.ShouldBe("123 MAIN ST, HARTFORD, XX 06103");
        LegacyContactMapping.ReadAddress(blank).Text.ShouldBeNull();
    }

    #endregion

    #region ReadRegionOnly

    [Theory(DisplayName = "ReadRegionOnly should build a region-only US or Canadian address from the state")]
    [InlineData("CT", "CT", "US")]
    [InlineData("ma", "MA", "US")]
    [InlineData("ON", "ON", "CA")]
    public void ReadRegionOnly_ShouldBuildRegionOnlyAddress(string state, string region, string country)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.CreateBlankContact(deceased: true) with { State = state };

        // Act
        var result = LegacyContactMapping.ReadRegionOnly(row);

        // Assert
        result.ShouldNotBeNull();
        result.Region.ShouldBe(region);
        result.Country.Value.ShouldBe(country);
        result.Street.ShouldBeEmpty();
        result.City.ShouldBeEmpty();
        result.PostalCode.ShouldBeEmpty();
        result.Coordinates.ShouldBeNull();
    }

    [Theory(DisplayName = "ReadRegionOnly should return null for a stand-in row or an unknown state")]
    [InlineData("CT", "99999")]
    [InlineData("XX", "")]
    [InlineData("", "")]
    public void ReadRegionOnly_ShouldReturnNull(string state, string zip)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.CreateBlankContact() with { State = state, Zip = zip };

        // Act
        var result = LegacyContactMapping.ReadRegionOnly(row);

        // Assert
        result.ShouldBeNull();
    }

    #endregion

    #region ReadEmail

    [Fact(DisplayName = "ReadEmail should return a valid email trimmed, keeping its case")]
    public void ReadEmail_ShouldReturnTrimmedEmail()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(email: "  Test.User@Domain.com ");

        // Act
        var result = LegacyContactMapping.ReadEmail(row);

        // Assert
        result.Kind.ShouldBe(LegacyEmailKind.Valid);
        result.EmailAddress.ShouldBe(EmailAddressFactory.Create("Test.User@Domain.com"));
    }

    [Theory(DisplayName = "ReadEmail should report blank for empty, whitespace or null")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ReadEmail_ShouldReportBlank(string? email)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create() with { Email = email };

        // Act
        var result = LegacyContactMapping.ReadEmail(row);

        // Assert
        result.Kind.ShouldBe(LegacyEmailKind.Blank);
        result.EmailAddress.ShouldBeNull();
    }

    [Theory(DisplayName = "ReadEmail should report invalid for text that is not an email")]
    [InlineData("not an email")]
    [InlineData("a@b")]
    [InlineData("two@@domain.com")]
    public void ReadEmail_ShouldReportInvalid(string email)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(email: email);

        // Act
        var result = LegacyContactMapping.ReadEmail(row);

        // Assert
        result.Kind.ShouldBe(LegacyEmailKind.Invalid);
        result.EmailAddress.ShouldBeNull();
    }

    #endregion
}
