using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Legacy;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyBowlerMappingTests
{
    [Fact(DisplayName = "MapGender should map 0 to Male")]
    public void MapGender_ShouldReturnMale_WhenZero()
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapGender(0);

        // Assert
        result.ShouldBe(Gender.Male);
    }

    [Fact(DisplayName = "MapGender should map 1 to Female")]
    public void MapGender_ShouldReturnFemale_WhenOne()
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapGender(1);

        // Assert
        result.ShouldBe(Gender.Female);
    }

    [Theory(DisplayName = "MapGender should return null for any other value")]
    [InlineData(-1, TestDisplayName = "Negative")]
    [InlineData(2, TestDisplayName = "Two")]
    [InlineData(99, TestDisplayName = "Large")]
    public void MapGender_ShouldReturnNull_WhenUnrecognized(int legacyGender)
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapGender(legacyGender);

        // Assert
        result.ShouldBeNull();
    }

    [Theory(DisplayName = "MapUsbcId should trim a value and map blank values to null")]
    [InlineData("4821-09317", "4821-09317", TestDisplayName = "Plain")]
    [InlineData("  4821-09317 ", "4821-09317", TestDisplayName = "Padded")]
    [InlineData("", null, TestDisplayName = "Empty")]
    [InlineData("   ", null, TestDisplayName = "Whitespace")]
    [InlineData(null, null, TestDisplayName = "Null")]
    public void MapUsbcId_ShouldTrimOrReturnNull(string? legacyUsbcId, string? expected)
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapUsbcId(legacyUsbcId);

        // Assert
        result.ShouldBe(expected);
    }

    [Fact(DisplayName = "MapDateOfBirth should convert a date and drop the time")]
    public void MapDateOfBirth_ShouldReturnDateOnly_WhenValuePresent()
    {
        // Arrange
        var legacy = new DateTime(1980, 5, 17, 13, 45, 0, DateTimeKind.Unspecified);

        // Act
        var result = LegacyBowlerMapping.MapDateOfBirth(legacy);

        // Assert
        result.ShouldBe(new DateOnly(1980, 5, 17));
    }

    [Fact(DisplayName = "MapDateOfBirth should return null when the legacy value is null")]
    public void MapDateOfBirth_ShouldReturnNull_WhenValueMissing()
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapDateOfBirth(null);

        // Assert
        result.ShouldBeNull();
    }

    [Theory(DisplayName = "MapSuffix should match known suffixes ignoring case, spaces and a trailing period")]
    [InlineData("Jr", "Jr", TestDisplayName = "Jr without period")]
    [InlineData("Jr.", "Jr", TestDisplayName = "Jr with period")]
    [InlineData("JR.", "Jr", TestDisplayName = "Jr upper case")]
    [InlineData("  sr. ", "Sr", TestDisplayName = "Sr padded and lower case")]
    [InlineData("II", "II", TestDisplayName = "II")]
    [InlineData("iii", "III", TestDisplayName = "III lower case")]
    [InlineData("IV.", "IV", TestDisplayName = "IV with period")]
    [InlineData("V", "V", TestDisplayName = "V")]
    public void MapSuffix_ShouldReturnMatchingSuffix_WhenRecognized(string legacySuffix, string expectedName)
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapSuffix(legacySuffix);

        // Assert
        result.ShouldBe(NameSuffix.FromName(expectedName));
    }

    [Theory(DisplayName = "MapSuffix should return null for blank or unknown values")]
    [InlineData(null, TestDisplayName = "Null")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    [InlineData("Esq", TestDisplayName = "Unknown")]
    public void MapSuffix_ShouldReturnNull_WhenBlankOrUnknown(string? legacySuffix)
    {
        // Arrange / Act
        var result = LegacyBowlerMapping.MapSuffix(legacySuffix);

        // Assert
        result.ShouldBeNull();
    }

    private const string SavedText = "123 MAIN ST, HARTFORD, CT 06103";

    [Fact(DisplayName = "CreateBowler should set the address, email and saved Software text from a readable row, with no coordinates")]
    public void CreateBowler_ShouldSetContact_WhenRowIsReadable()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create();

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        var bowler = result.Value.Bowler;
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Street.ShouldBe(LegacyBowlerRowFactory.ValidStreet);
        bowler.Address.Coordinates.ShouldBeNull();
        bowler.EmailAddress.ShouldBe(EmailAddressFactory.Create());
        bowler.LegacyAddressText.ShouldBe(SavedText);
        result.Value.ContactProblems.ShouldBeEmpty();
    }

    [Fact(DisplayName = "CreateBowler should leave address and email null and report no problem for a blank row")]
    public void CreateBowler_ShouldLeaveContactNull_WhenRowIsBlank()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.CreateBlankContact();

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.Value.Bowler.Address.ShouldBeNull();
        result.Value.Bowler.EmailAddress.ShouldBeNull();
        result.Value.Bowler.LegacyAddressText.ShouldBeNull();
        result.Value.ContactProblems.ShouldBeEmpty();
    }

    [Fact(DisplayName = "CreateBowler should report AddressUnreadable and still build the bowler without an address")]
    public void CreateBowler_ShouldReportAddressUnreadable()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(state: "XX");

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Bowler.Address.ShouldBeNull();
        result.Value.ContactProblems.ShouldBe([LegacyContactProblem.AddressUnreadable]);
    }

    [Fact(DisplayName = "CreateBowler should report EmailInvalid and still build the bowler without an email")]
    public void CreateBowler_ShouldReportEmailInvalid()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(email: "not an email");

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Bowler.EmailAddress.ShouldBeNull();
        result.Value.Bowler.Address.ShouldNotBeNull();
        result.Value.ContactProblems.ShouldBe([LegacyContactProblem.EmailInvalid]);
    }

    [Fact(DisplayName = "CreateBowler should report StandInWithoutAddress for a stand-in row and save its text but no address")]
    public void CreateBowler_ShouldReportStandInWithoutAddress()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(zip: LegacyBowlerRowFactory.StandInZip);

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.Value.Bowler.Address.ShouldBeNull();
        result.Value.Bowler.LegacyAddressText.ShouldBe("123 MAIN ST, HARTFORD, CT 99999");
        result.Value.ContactProblems.ShouldBe([LegacyContactProblem.StandInWithoutAddress]);
    }

    [Fact(DisplayName = "CreateBowler should mark a deceased row: no email, region-only address, no saved text")]
    public void CreateBowler_ShouldMarkDeceasedRow()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(deceased: true);

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        var bowler = result.Value.Bowler;
        bowler.IsDeceased.ShouldBeTrue();
        bowler.EmailAddress.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBeNull();
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Region.ShouldBe("CT");
        bowler.Address.Street.ShouldBeEmpty();
        bowler.Address.Coordinates.ShouldBeNull();
        result.Value.ContactProblems.ShouldBeEmpty();
    }

    [Theory(DisplayName = "CreateBowler should give a deceased row with only a state a region-only address and report no problem")]
    [InlineData("CT", "US", TestDisplayName = "CT, US")]
    [InlineData("ON", "CA", TestDisplayName = "ON, CA")]
    public void CreateBowler_ShouldGiveRegionOnlyAddress_WhenDeceasedRowHasOnlyState(string state, string country)
    {
        // Arrange
        var row = LegacyBowlerRowFactory.CreateBlankContact(deceased: true) with { State = state };

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        var address = result.Value.Bowler.Address;
        address.ShouldNotBeNull();
        address.Region.ShouldBe(state);
        address.Country.Value.ShouldBe(country);
        address.Street.ShouldBeEmpty();
        result.Value.ContactProblems.ShouldBeEmpty();
    }

    [Fact(DisplayName = "CreateBowler should keep the date of birth on a deceased row")]
    public void CreateBowler_ShouldKeepDateOfBirth_WhenRowIsDeceased()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(dateOfBirth: new DateTime(1950, 3, 4, 0, 0, 0, DateTimeKind.Unspecified), deceased: true);

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.Value.Bowler.DateOfBirth.ShouldBe(new DateOnly(1950, 3, 4));
    }

    [Fact(DisplayName = "CreateBowler should extract a quoted nickname")]
    public void CreateBowler_ShouldExtractQuotedNickname()
    {
        // Arrange
        var row = LegacyBowlerRowFactory.Create(firstName: "David \"Bulldog\"");

        // Act
        var result = LegacyBowlerMapping.CreateBowler(row, NullLogger.Instance);

        // Assert
        result.Value.Bowler.Name.FirstName.ShouldBe("David");
        result.Value.Bowler.Name.Nickname.ShouldBe("Bulldog");
    }

    [Fact(DisplayName = "CreateBowler should log each contact problem with the legacy bowler id and no address or email")]
    public void CreateBowler_ShouldLogContactProblems_WithoutAddressOrEmail()
    {
        // Arrange
        var logger = new FakeLogger();
        var row = LegacyBowlerRowFactory.Create(id: 4242, state: "XX", email: "secret person@x");

        // Act
        LegacyBowlerMapping.CreateBowler(row, logger);

        // Assert
        var records = logger.Collector.GetSnapshot();
        records.Count.ShouldBe(2);
        records.ShouldAllBe(record => record.Level == LogLevel.Warning && record.Message.Contains("4242", StringComparison.Ordinal));
        records.ShouldContain(record => record.Message.Contains("AddressUnreadable", StringComparison.Ordinal));
        records.ShouldContain(record => record.Message.Contains("EmailInvalid", StringComparison.Ordinal));
        records.ShouldAllBe(record => !record.Message.Contains("Main", StringComparison.OrdinalIgnoreCase)
            && !record.Message.Contains("Hartford", StringComparison.OrdinalIgnoreCase)
            && !record.Message.Contains("secret", StringComparison.OrdinalIgnoreCase));
    }

    private static Bowler BowlerWithAddress(string? savedText = SavedText, bool withCoordinates = true)
        => BowlerFactory.Create(
            address: AddressFactory.CreateUsAddress(
                street: "123 Main St", city: "Hartford", postalCode: "06103",
                coordinates: withCoordinates ? AddressFactory.ValidCoordinates : null),
            legacyAddressText: savedText);

    [Fact(DisplayName = "ApplyContact should keep the website address and saved text when the Software address is blank")]
    public void ApplyContact_ShouldKeepAddressAndText_WhenSoftwareAddressIsBlank()
    {
        // Arrange
        var bowler = BowlerWithAddress();
        var address = bowler.Address;
        var row = LegacyBowlerRowFactory.CreateBlankContact();

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        bowler.Address.ShouldBe(address);
        bowler.LegacyAddressText.ShouldBe(SavedText);
    }

    [Fact(DisplayName = "ApplyContact should keep the website email when the Software email is blank")]
    public void ApplyContact_ShouldKeepEmail_WhenSoftwareEmailIsBlank()
    {
        // Arrange
        var bowler = BowlerFactory.Create(emailAddress: EmailAddressFactory.Create("keep@domain.com"));
        var row = LegacyBowlerRowFactory.CreateBlankContact();

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        bowler.EmailAddress!.Value.ShouldBe("keep@domain.com");
    }

    [Fact(DisplayName = "ApplyContact should replace a different address, clear the coordinates and update the saved text")]
    public void ApplyContact_ShouldReplaceDifferentAddress()
    {
        // Arrange
        var bowler = BowlerWithAddress();
        var row = LegacyBowlerRowFactory.Create(street: "456 Elm St");

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeTrue();
        bowler.Address!.Street.ShouldBe("456 Elm St");
        bowler.Address.Coordinates.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe("456 ELM ST, HARTFORD, CT 06103");
    }

    [Theory(DisplayName = "ApplyContact should change nothing for the same address written differently")]
    [InlineData("123 MAIN ST", "Hartford", "CT", "06103", TestDisplayName = "123 MAIN ST, Hartford, CT, 06103")]
    [InlineData("  123   main   st ", " hartford ", "ct", " 06103 ", TestDisplayName = "padded 123 main st, padded hartford, ct, padded 06103")]
    [InlineData("123 Main St", "Hartford", "CT", "06103", TestDisplayName = "123 Main St, Hartford, CT, 06103")]
    public void ApplyContact_ShouldChangeNothing_WhenAddressIsTheSameWrittenDifferently(
        string street, string city, string state, string zip)
    {
        // Arrange
        var bowler = BowlerWithAddress();
        var address = bowler.Address;
        var row = LegacyBowlerRowFactory.Create(street: street, city: city, state: state, zip: zip, email: string.Empty);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        bowler.Address.ShouldBe(address);
        bowler.Address!.Coordinates.ShouldNotBeNull();
    }

    [Fact(DisplayName = "ApplyContact should change nothing for a website street and unit that match the Software's one-line street")]
    public void ApplyContact_ShouldChangeNothing_WhenWebsiteSplitsStreetAndUnit()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            address: AddressFactory.CreateUsAddress(street: "123 Main St", unit: "Apt 4", city: "Hartford", postalCode: "06103"),
            legacyAddressText: "123 MAIN ST APT 4, HARTFORD, CT 06103");
        var row = LegacyBowlerRowFactory.Create(street: "123 Main St Apt 4", email: string.Empty);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        bowler.Address!.Unit.ShouldBe("Apt 4");
    }

    [Fact(DisplayName = "ApplyContact should save the text but keep the address and coordinates when the address matches and no text was saved")]
    public void ApplyContact_ShouldSaveText_WhenAddressMatchesAndNoTextWasSaved()
    {
        // Arrange
        var bowler = BowlerWithAddress(savedText: null);
        var address = bowler.Address;
        var row = LegacyBowlerRowFactory.Create();

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeTrue();
        bowler.LegacyAddressText.ShouldBe(SavedText);
        bowler.Address.ShouldBe(address);
        bowler.Address!.Coordinates.ShouldNotBeNull();
    }

    [Fact(DisplayName = "ApplyContact should change nothing for a stand-in whose text matches the saved text")]
    public void ApplyContact_ShouldChangeNothing_WhenStandInTextMatches()
    {
        // Arrange
        var bowler = BowlerWithAddress(savedText: "123 MAIN ST, HARTFORD, CT 99999");
        var row = LegacyBowlerRowFactory.Create(zip: LegacyBowlerRowFactory.StandInZip, email: string.Empty);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        result.Problems.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ApplyContact should keep the website address, replace the saved text and report StandInChanged when the stand-in text changed")]
    public void ApplyContact_ShouldReportStandInChanged_WhenTextChanged()
    {
        // Arrange
        var bowler = BowlerWithAddress(savedText: "OLD TEXT");
        var address = bowler.Address;
        var row = LegacyBowlerRowFactory.Create(zip: LegacyBowlerRowFactory.StandInZip);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeTrue();
        result.Problems.ShouldBe([LegacyContactProblem.StandInChanged]);
        bowler.Address.ShouldBe(address);
        bowler.LegacyAddressText.ShouldBe("123 MAIN ST, HARTFORD, CT 99999");
    }

    [Fact(DisplayName = "ApplyContact should report StandInChanged when a stand-in row meets a website address with no saved text")]
    public void ApplyContact_ShouldReportStandInChanged_WhenNoTextWasSaved()
    {
        // Arrange
        var bowler = BowlerWithAddress(savedText: null);
        var row = LegacyBowlerRowFactory.Create(zip: LegacyBowlerRowFactory.StandInZip);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Problems.ShouldBe([LegacyContactProblem.StandInChanged]);
    }

    [Fact(DisplayName = "ApplyContact should report StandInWithoutAddress and leave the address null for a stand-in when the website has none")]
    public void ApplyContact_ShouldReportStandInWithoutAddress()
    {
        // Arrange
        var bowler = BowlerFactory.Create();
        var row = LegacyBowlerRowFactory.Create(zip: LegacyBowlerRowFactory.StandInZip);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Problems.ShouldBe([LegacyContactProblem.StandInWithoutAddress]);
        bowler.Address.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBe("123 MAIN ST, HARTFORD, CT 99999");
    }

    [Fact(DisplayName = "ApplyContact should keep the website address and saved text and report AddressUnreadable")]
    public void ApplyContact_ShouldReportAddressUnreadable()
    {
        // Arrange
        var bowler = BowlerWithAddress();
        var address = bowler.Address;
        var row = LegacyBowlerRowFactory.Create(state: "XX", email: string.Empty);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        result.Problems.ShouldBe([LegacyContactProblem.AddressUnreadable]);
        bowler.Address.ShouldBe(address);
        bowler.LegacyAddressText.ShouldBe(SavedText);
    }

    [Fact(DisplayName = "ApplyContact should keep the website email and report EmailInvalid")]
    public void ApplyContact_ShouldReportEmailInvalid()
    {
        // Arrange
        var bowler = BowlerFactory.Create(emailAddress: EmailAddressFactory.Create("keep@domain.com"));
        var row = LegacyBowlerRowFactory.CreateBlankContact() with { Email = "not an email" };

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Problems.ShouldBe([LegacyContactProblem.EmailInvalid]);
        bowler.EmailAddress!.Value.ShouldBe("keep@domain.com");
    }

    [Fact(DisplayName = "ApplyContact should change nothing when the email differs only in case")]
    public void ApplyContact_ShouldChangeNothing_WhenEmailDiffersOnlyInCase()
    {
        // Arrange
        var bowler = BowlerFactory.Create(emailAddress: EmailAddressFactory.Create("Test@Domain.com"));
        var row = LegacyBowlerRowFactory.CreateBlankContact() with { Email = "test@domain.com" };

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeFalse();
        bowler.EmailAddress!.Value.ShouldBe("Test@Domain.com");
    }

    [Fact(DisplayName = "ApplyContact should replace a different email with the trimmed Software text")]
    public void ApplyContact_ShouldReplaceDifferentEmail()
    {
        // Arrange
        var bowler = BowlerFactory.Create(emailAddress: EmailAddressFactory.Create("old@domain.com"));
        var row = LegacyBowlerRowFactory.CreateBlankContact() with { Email = "  new@domain.com " };

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeTrue();
        bowler.EmailAddress!.Value.ShouldBe("new@domain.com");
    }

    [Fact(DisplayName = "ApplyContact should set the email when the website has none")]
    public void ApplyContact_ShouldSetEmail_WhenWebsiteHasNone()
    {
        // Arrange
        var bowler = BowlerFactory.Create();
        var row = LegacyBowlerRowFactory.CreateBlankContact() with { Email = "new@domain.com" };

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        result.Changed.ShouldBeTrue();
        bowler.EmailAddress!.Value.ShouldBe("new@domain.com");
    }

    [Fact(DisplayName = "ApplyContact should mark a bowler from a deceased row once and report Changed only the first time")]
    public void ApplyContact_ShouldMarkOnce()
    {
        // Arrange
        var bowler = BowlerWithAddress();
        var row = LegacyBowlerRowFactory.Create(deceased: true);

        // Act
        var first = LegacyBowlerMapping.ApplyContact(bowler, row);
        var second = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        first.Changed.ShouldBeTrue();
        second.Changed.ShouldBeFalse();
        bowler.IsDeceased.ShouldBeTrue();
    }

    [Fact(DisplayName = "ApplyContact should never clear the mark when the row is not marked")]
    public void ApplyContact_ShouldNeverClearMark()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);
        var row = LegacyBowlerRowFactory.Create(deceased: false);

        // Act
        LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        bowler.IsDeceased.ShouldBeTrue();
    }

    [Fact(DisplayName = "ApplyContact should not give a deceased bowler an address or email from an unmarked row")]
    public void ApplyContact_ShouldNotGiveDeceasedBowlerContactFromUnmarkedRow()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);
        var row = LegacyBowlerRowFactory.Create(deceased: false);

        // Act
        var result = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        bowler.EmailAddress.ShouldBeNull();
        bowler.LegacyAddressText.ShouldBeNull();
        bowler.Address.ShouldNotBeNull();
        bowler.Address.Street.ShouldBeEmpty();
        bowler.Address.City.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ApplyContact should give a deceased bowler with no address a region-only address once")]
    public void ApplyContact_ShouldGiveRegionOnlyAddressOnce()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);
        var row = LegacyBowlerRowFactory.CreateBlankContact(deceased: true) with { State = "CT" };

        // Act
        var first = LegacyBowlerMapping.ApplyContact(bowler, row);
        var second = LegacyBowlerMapping.ApplyContact(bowler, row);

        // Assert
        first.Changed.ShouldBeTrue();
        second.Changed.ShouldBeFalse();
        bowler.Address!.Region.ShouldBe("CT");
    }
}