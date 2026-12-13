using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Legacy;
using Neba.TestFactory.TaxReporting;

using static Neba.TestFactory.TaxReporting.BowlerTaxProfileFactory;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyNameComparisonTests
{
    [Fact(DisplayName = "A software-owned name should record no differences")]
    public void Compare_ShouldRecordNothing_WhenSoftwareOwned()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.CreateFailed();
        var row = LegacyBowlerRowFactory.Create(lastName: "Smyth");

        // Act
        var changed = profile.CompareNameWithSoftware(NameFactory.Create("David", "Smith"), row, ValidAt);

        // Assert
        changed.ShouldBeFalse();
        profile.Differences.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An owned name should record a difference once and clear it when they agree")]
    public void Compare_ShouldRecordAndClear_WhenWebsiteOwned()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned();
        var name = NameFactory.Create("David", "Smith");
        var differs = LegacyBowlerRowFactory.Create(firstName: "David", lastName: "Smyth");
        var agrees = LegacyBowlerRowFactory.Create(firstName: "David", lastName: "Smith");

        // Act
        var first = profile.CompareNameWithSoftware(name, differs, ValidAt);
        var repeat = profile.CompareNameWithSoftware(name, differs, ValidAt);
        var recorded = profile.Differences.Select(difference => difference.Field).ToList();
        var cleared = profile.CompareNameWithSoftware(name, agrees, ValidAt);

        // Assert
        first.ShouldBeTrue();
        repeat.ShouldBeFalse();
        recorded.ShouldBe([OwnedField.LastName]);
        cleared.ShouldBeTrue();
        profile.Differences.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A quoted nickname and a suffix code should not count as differences")]
    public void Compare_ShouldIgnoreNicknameAndSuffixCode()
    {
        // Arrange
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned();
        var name = NameFactory.Create("David", "Smith");
        var row = LegacyBowlerRowFactory.Create(firstName: "David \"Ace\"", lastName: "Smith");

        // Act
        var changed = profile.CompareNameWithSoftware(name, row, ValidAt);

        // Assert
        changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "An owned legal name should be kept while the nickname and other fields are copied")]
    public void ApplyLegacyUpdate_ShouldKeepOwnedName()
    {
        // Arrange
        var bowler = BowlerFactory.Create(name: NameFactory.Create("David", "Smith-Jones"), usbcId: "1111-1111");
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id);
        var row = LegacyBowlerRowFactory.Create(firstName: "Dave \"Ace\"", lastName: "Smyth", usbcId: "4821-09317");

        // Act
        var result = bowler.ApplyLegacyUpdate(row, profile, ValidAt, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        bowler.Name.FirstName.ShouldBe("David");
        bowler.Name.LastName.ShouldBe("Smith-Jones");
        bowler.Name.Nickname.ShouldBe("Ace");
        bowler.UsbcId.ShouldBe("4821-09317");
    }

    [Fact(DisplayName = "A blank Software name should not fail a bowler whose name the website owns")]
    public void ApplyLegacyUpdate_ShouldSucceed_WhenOwnedAndSoftwareNameBlank()
    {
        // Arrange
        var bowler = BowlerFactory.Create();
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id);
        var row = LegacyBowlerRowFactory.Create(lastName: " ");

        // Act
        var result = bowler.ApplyLegacyUpdate(row, profile, ValidAt, NullLogger.Instance);

        // Assert
        result.IsError.ShouldBeFalse();
        profile.Differences.ShouldContain(difference => difference.Field == OwnedField.LastName);
    }

    [Fact(DisplayName = "A new difference alone should count as a change")]
    public void ApplyLegacyUpdate_ShouldReportChanged_WhenOnlyADifferenceIsNew()
    {
        // Arrange
        var bowler = BowlerFactory.Create();
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id);
        bowler.ApplyLegacyUpdate(LegacyBowlerRowFactory.Create(), profile: null, ValidAt, NullLogger.Instance);
        var row = LegacyBowlerRowFactory.Create(middleInitial: "Q");

        // Act
        var result = bowler.ApplyLegacyUpdate(row, profile, ValidAt, NullLogger.Instance);

        // Assert
        result.Value.Changed.ShouldBeTrue();
    }
}
