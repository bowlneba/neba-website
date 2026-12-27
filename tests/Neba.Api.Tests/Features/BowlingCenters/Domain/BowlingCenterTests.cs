using Neba.Api.Contacts.Domain;
using Neba.Api.Features.BowlingCenters.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Features.BowlingCenters.Domain;

[UnitTest]
[Component("BowlingCenters")]
public sealed class BowlingCenterTests
{
    // ── EF owned-collection fixup regression ────────────────────────────────
    // Guards BowlingCenter.PhoneNumbers against reverting from `new List<PhoneNumber>()` back to the
    // `[]` collection-expression form (e.g. via an IDE0305/IDE0028/SonarQube "simplify collection
    // initialization" suggestion). Target-typed to the IReadOnlyCollection<PhoneNumber> property,
    // `[]` resolves to a fixed-size PhoneNumber[] at runtime, and EF's owned-collection fixup throws
    // NotSupportedException when it tries to Add into that array while materializing the aggregate.
    // See CLAUDE.md "EF Core Navigation Fixup" for the full writeup.

    [Fact(DisplayName = "PhoneNumbers property initializer default supports Add, as EF's owned-collection fixup requires")]
    public void PhoneNumbers_PropertyInitializerDefault_ShouldSupportAdd_ForEfFixup()
    {
        // Arrange
        var bowlingCenter = new BowlingCenter();
        var mutablePhoneNumbers = (ICollection<PhoneNumber>)bowlingCenter.PhoneNumbers;

        // Act & Assert — a fixed-size array throws NotSupportedException here instead
        Should.NotThrow(() => mutablePhoneNumbers.Add(PhoneNumberFactory.Create()));
    }

    [Fact(DisplayName = "VerifyAddress should replace the address")]
    public void VerifyAddress_ShouldReplaceAddress()
    {
        // Arrange
        var bowlingCenter = BowlingCenterFactory.Create();
        var address = AddressFactory.CreateUsAddress(street: "9 New St", coordinates: AddressFactory.ValidCoordinates);

        // Act
        var result = bowlingCenter.VerifyAddress(address);

        // Assert
        result.IsError.ShouldBeFalse();
        bowlingCenter.Address.ShouldBe(address);
    }

    [Fact(DisplayName = "VerifyAddress should refuse an address without coordinates")]
    public void VerifyAddress_ShouldFail_WhenAddressHasNoCoordinates()
    {
        // Arrange
        var bowlingCenter = BowlingCenterFactory.Create();
        var current = bowlingCenter.Address;

        // Act
        var result = bowlingCenter.VerifyAddress(AddressFactory.CreateUsAddress(street: "9 New St"));

        // Assert
        result.FirstError.ShouldBe(BowlingCenterErrors.AddressCoordinatesRequired);
        bowlingCenter.Address.ShouldBe(current);
    }

    [Theory(DisplayName = "VerifyAddress should refuse an address outside the United States")]
    [InlineData(true, TestDisplayName = "With coordinates")]
    [InlineData(false, TestDisplayName = "Without coordinates")]
    public void VerifyAddress_ShouldFail_WhenAddressIsNotInUnitedStates(bool hasCoordinates)
    {
        // Arrange
        var bowlingCenter = BowlingCenterFactory.Create();
        var current = bowlingCenter.Address;
        var canadian = AddressFactory.CreateCanadianAddress(
            coordinates: hasCoordinates ? AddressFactory.ValidCoordinates : null);

        // Act
        var result = bowlingCenter.VerifyAddress(canadian);

        // Assert
        result.FirstError.ShouldBe(BowlingCenterErrors.AddressMustBeInUnitedStates);
        bowlingCenter.Address.ShouldBe(current);
    }

    [Fact(DisplayName = "ReconfigureLanes should replace the lane ranges")]
    public void ReconfigureLanes_ShouldReplaceRanges()
    {
        // Arrange
        var bowlingCenter = BowlingCenterFactory.Create();
        var low = LaneRangeFactory.Create(startLane: 1, endLane: 22);
        var high = LaneRangeFactory.Create(startLane: 27, endLane: 60);

        // Act
        var result = bowlingCenter.ReconfigureLanes([low, high]);

        // Assert
        result.IsError.ShouldBeFalse();
        bowlingCenter.Lanes.Ranges.ShouldBe([low, high]);
    }

    [Fact(DisplayName = "ReconfigureLanes should keep the current configuration for an equal set in another order")]
    public void ReconfigureLanes_ShouldKeepInstance_WhenSetIsEqual()
    {
        // Arrange
        var low = LaneRangeFactory.Create(startLane: 1, endLane: 22);
        var high = LaneRangeFactory.Create(startLane: 27, endLane: 60);
        var bowlingCenter = BowlingCenterFactory.Create(lanes: LaneConfigurationFactory.Create([low, high]));
        var current = bowlingCenter.Lanes;

        // Act
        var result = bowlingCenter.ReconfigureLanes([high, low]);

        // Assert
        result.IsError.ShouldBeFalse();
        bowlingCenter.Lanes.ShouldBeSameAs(current);
    }

    [Fact(DisplayName = "ReconfigureLanes should return the errors and keep the current ranges")]
    public void ReconfigureLanes_ShouldFail_WhenRangesOverlap()
    {
        // Arrange
        var bowlingCenter = BowlingCenterFactory.Create();
        var current = bowlingCenter.Lanes;

        // Act
        var result = bowlingCenter.ReconfigureLanes(
        [
            LaneRangeFactory.Create(startLane: 1, endLane: 10),
            LaneRangeFactory.Create(startLane: 5, endLane: 14)
        ]);

        // Assert
        result.FirstError.Code.ShouldBe("LaneConfiguration.Ranges.Overlapping");
        bowlingCenter.Lanes.ShouldBeSameAs(current);
    }
}
