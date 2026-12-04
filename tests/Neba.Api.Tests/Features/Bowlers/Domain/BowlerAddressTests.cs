using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerAddressTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private static Address VerifiedUsAddress(string? street = null)
        => AddressFactory.CreateUsAddress(street: street, coordinates: AddressFactory.ValidCoordinates);

    private static Bowler FailedSendBowler()
        => BowlerFactory.Create(softwareAddressStatus: SoftwareAddressStatus.Failed);

    [Fact(DisplayName = "VerifyAddress should refuse an address without coordinates")]
    public void VerifyAddress_ShouldFail_WhenAddressHasNoCoordinates()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyId: BowlerFactory.ValidSoftwareLegacyId);

        // Act
        var result = bowler.VerifyAddress(AddressFactory.CreateUsAddress(), writeBackAvailable: true, Now);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressCoordinatesRequired);
        bowler.Address.ShouldBeNull();
    }

    [Fact(DisplayName = "VerifyAddress should refuse a deceased bowler as not found")]
    public void VerifyAddress_ShouldFail_WhenBowlerIsDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        var result = bowler.VerifyAddress(VerifiedUsAddress(), writeBackAvailable: true, Now);

        // Assert
        result.FirstError.Code.ShouldBe("Bowler.NotFound");
        bowler.Address.ShouldBeNull();
    }

    [Fact(DisplayName = "VerifyAddress should queue a send for a US address of a bowler the software knows")]
    public void VerifyAddress_ShouldSetPending_WhenEligible()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyId: BowlerFactory.ValidSoftwareLegacyId);
        var address = VerifiedUsAddress();

        // Act
        var result = bowler.VerifyAddress(address, writeBackAvailable: true, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        bowler.Address.ShouldBe(address);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        bowler.SoftwareAddressStatusAt.ShouldBe(Now);
        bowler.DomainEvents.ShouldHaveSingleItem().ShouldBe(new BowlerAddressSendRequested { BowlerId = bowler.Id });
    }

    [Fact(DisplayName = "VerifyAddress should not queue a send when write-back is off")]
    public void VerifyAddress_ShouldNotSetPending_WhenWriteBackIsOff()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyId: BowlerFactory.ValidSoftwareLegacyId);

        // Act
        bowler.VerifyAddress(VerifiedUsAddress(), writeBackAvailable: false, Now);

        // Assert
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
        bowler.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "VerifyAddress should not queue a send for an address outside the United States")]
    public void VerifyAddress_ShouldNotSetPending_WhenAddressIsNotUs()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyId: BowlerFactory.ValidSoftwareLegacyId);

        // Act
        bowler.VerifyAddress(
            AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates), writeBackAvailable: true, Now);

        // Assert
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "VerifyAddress should not queue a send for a bowler the software does not know")]
    public void VerifyAddress_ShouldNotSetPending_WhenBowlerHasNoLegacyId()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        bowler.VerifyAddress(VerifiedUsAddress(), writeBackAvailable: true, Now);

        // Assert
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ChangeAddress should clear the cannot-be-verified mark")]
    public void ChangeAddress_ShouldClearMark()
    {
        // Arrange
        var bowler = BowlerFactory.Create(addressCannotBeVerified: true);

        // Act
        bowler.ChangeAddress(VerifiedUsAddress());

        // Assert
        bowler.AddressCannotBeVerified.ShouldBeFalse();
    }

    [Fact(DisplayName = "ChangeAddress should clear the send status and its time and keep the previous text")]
    public void ChangeAddress_ShouldClearStatusAndKeepPreviousText()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            softwareAddressStatus: SoftwareAddressStatus.Failed, softwarePreviousAddressText: "OLD TEXT");

        // Act
        bowler.ChangeAddress(VerifiedUsAddress("9 New St"));

        // Assert
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
        bowler.SoftwarePreviousAddressText.ShouldBe("OLD TEXT");
    }

    [Fact(DisplayName = "KeepTypedAddress should save the address without coordinates")]
    public void KeepTypedAddress_ShouldDropCoordinates()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        var result = bowler.KeepTypedAddress(VerifiedUsAddress(), cannotBeVerified: false);

        // Assert
        result.IsError.ShouldBeFalse();
        bowler.Address!.Coordinates.ShouldBeNull();
        bowler.AddressCannotBeVerified.ShouldBeFalse();
    }

    [Fact(DisplayName = "KeepTypedAddress should set the mark when asked")]
    public void KeepTypedAddress_ShouldSetMark()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        bowler.KeepTypedAddress(AddressFactory.CreateUsAddress(), cannotBeVerified: true);

        // Assert
        bowler.AddressCannotBeVerified.ShouldBeTrue();
    }

    [Fact(DisplayName = "KeepTypedAddress should refuse the mark on an address with no street")]
    public void KeepTypedAddress_ShouldFail_WhenMarkedWithoutStreet()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        var result = bowler.KeepTypedAddress(Address.CreateRegionOnly(UsState.Connecticut), cannotBeVerified: true);

        // Assert
        result.FirstError.ShouldBe(AddressErrors.StreetIsRequired);
        bowler.Address.ShouldBeNull();
    }

    [Fact(DisplayName = "KeepTypedAddress should change nothing when the text matches the verified address")]
    public void KeepTypedAddress_ShouldChangeNothing_WhenTextMatchesVerifiedAddress()
    {
        // Arrange
        var bowler = FailedSendBowler();
        var current = bowler.Address!;

        // Act
        var result = bowler.KeepTypedAddress(AddressFactory.CreateUsAddress(), cannotBeVerified: false);

        // Assert
        result.IsError.ShouldBeFalse();
        bowler.Address.ShouldBe(current);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Failed);
    }

    [Fact(DisplayName = "KeepTypedAddress should refuse the mark when the text matches the verified address")]
    public void KeepTypedAddress_ShouldFail_WhenMarkedAndTextMatchesVerifiedAddress()
    {
        // Arrange
        var bowler = BowlerFactory.Create(address: VerifiedUsAddress());

        // Act
        var result = bowler.KeepTypedAddress(AddressFactory.CreateUsAddress(), cannotBeVerified: true);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.CannotBeVerifiedHasCoordinates);
        bowler.AddressCannotBeVerified.ShouldBeFalse();
        bowler.Address!.Coordinates.ShouldNotBeNull();
    }

    [Fact(DisplayName = "KeepTypedAddress should replace a verified address when the text differs")]
    public void KeepTypedAddress_ShouldReplaceVerifiedAddress_WhenTextDiffers()
    {
        // Arrange
        var bowler = FailedSendBowler();

        // Act
        bowler.KeepTypedAddress(AddressFactory.CreateUsAddress(street: "9 New St"), cannotBeVerified: false);

        // Assert
        bowler.Address!.Street.ShouldBe("9 New St");
        bowler.Address.Coordinates.ShouldBeNull();
        bowler.SoftwareAddressStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "KeepTypedAddress should refuse a deceased bowler as not found")]
    public void KeepTypedAddress_ShouldFail_WhenBowlerIsDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        var result = bowler.KeepTypedAddress(AddressFactory.CreateUsAddress(), cannotBeVerified: false);

        // Assert
        result.FirstError.Code.ShouldBe("Bowler.NotFound");
    }

    [Fact(DisplayName = "RetrySoftwareSend should queue a failed send again")]
    public void RetrySoftwareSend_ShouldSetPending_WhenFailed()
    {
        // Arrange
        var bowler = FailedSendBowler();

        // Act
        var result = bowler.RetrySoftwareSend(writeBackAvailable: true, Now);

        // Assert
        result.IsError.ShouldBeFalse();
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
        bowler.SoftwareAddressStatusAt.ShouldBe(Now);
        bowler.DomainEvents.ShouldHaveSingleItem().ShouldBe(new BowlerAddressSendRequested { BowlerId = bowler.Id });
    }

    [Theory(DisplayName = "RetrySoftwareSend should accept a pending send only once it is older than the cutoff")]
    [InlineData(-1, false, TestDisplayName = "Just inside the cutoff")]
    [InlineData(0, false, TestDisplayName = "Exactly on the cutoff")]
    [InlineData(1, true, TestDisplayName = "Just past the cutoff")]
    public void RetrySoftwareSend_ShouldDependOnCutoff_WhenPending(int secondsPastCutoff, bool accepted)
    {
        // Arrange
        var queuedAt = Now - Bowler.PendingSendCutoff - TimeSpan.FromSeconds(secondsPastCutoff);
        var bowler = BowlerFactory.Create(
            softwareAddressStatus: SoftwareAddressStatus.Pending, softwareAddressStatusAt: queuedAt);

        // Act
        var result = bowler.RetrySoftwareSend(writeBackAvailable: true, Now);

        // Assert
        result.IsError.ShouldBe(!accepted);
        bowler.SoftwareAddressStatusAt.ShouldBe(accepted ? Now : queuedAt);
    }

    [Theory(DisplayName = "RetrySoftwareSend should refuse a send that cannot be retried")]
    [InlineData(null, TestDisplayName = "Nothing outstanding")]
    [InlineData("TooLong", TestDisplayName = "Too long")]
    [InlineData("ChangedInSoftware", TestDisplayName = "Changed in the software")]
    public void RetrySoftwareSend_ShouldFail_WhenStatusCannotBeRetried(string? statusName)
    {
        // Arrange
        var status = statusName is null ? null : SoftwareAddressStatus.FromName(statusName);
        var bowler = BowlerFactory.Create(
            legacyId: BowlerFactory.ValidSoftwareLegacyId, address: VerifiedUsAddress(), softwareAddressStatus: status);

        // Act
        var result = bowler.RetrySoftwareSend(writeBackAvailable: true, Now);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressSendNotRetryable);
        bowler.SoftwareAddressStatus.ShouldBe(status);
        bowler.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "RetrySoftwareSend should refuse when write-back is off")]
    public void RetrySoftwareSend_ShouldFail_WhenWriteBackIsOff()
    {
        // Arrange
        var bowler = FailedSendBowler();

        // Act
        var result = bowler.RetrySoftwareSend(writeBackAvailable: false, Now);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressSendNotRetryable);
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Failed);
    }

    [Fact(DisplayName = "RecordSoftwareAddressWritten should keep the replaced text and clear the status")]
    public void RecordSoftwareAddressWritten_ShouldKeepReplacedText()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyAddressText: "OLD TEXT", softwareAddressStatus: SoftwareAddressStatus.Failed);

        // Act
        bowler.RecordSoftwareAddressWritten("NEW TEXT", replacedText: null, stillCurrent: true);

        // Assert
        bowler.LegacyAddressText.ShouldBe("NEW TEXT");
        bowler.SoftwarePreviousAddressText.ShouldBe("OLD TEXT");
        bowler.SoftwareAddressStatus.ShouldBeNull();
    }

    [Fact(DisplayName = "RecordSoftwareAddressWritten should keep an empty previous text when the software was blank")]
    public void RecordSoftwareAddressWritten_ShouldKeepEmptyText_WhenNothingWasSynced()
    {
        // Arrange
        var bowler = BowlerFactory.Create();

        // Act
        bowler.RecordSoftwareAddressWritten("NEW TEXT", replacedText: null, stillCurrent: true);

        // Assert
        bowler.SoftwarePreviousAddressText.ShouldBe(string.Empty);
    }

    [Theory(DisplayName = "RecordSoftwareAddressWritten should keep the text really replaced over the last synced one")]
    [InlineData("", TestDisplayName = "Blank")]
    [InlineData("SEEN TEXT", TestDisplayName = "Another text")]
    public void RecordSoftwareAddressWritten_ShouldKeepSeenText_WhenGiven(string seen)
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyAddressText: "OLD TEXT");

        // Act
        bowler.RecordSoftwareAddressWritten("NEW TEXT", replacedText: seen, stillCurrent: true);

        // Assert
        bowler.SoftwarePreviousAddressText.ShouldBe(seen);
    }

    [Fact(DisplayName = "RecordSoftwareAddressWritten should not overwrite the previous text when repeated")]
    public void RecordSoftwareAddressWritten_ShouldNotOverwritePreviousText_WhenRepeated()
    {
        // Arrange
        var bowler = BowlerFactory.Create(legacyAddressText: "OLD TEXT");
        bowler.RecordSoftwareAddressWritten("NEW TEXT", replacedText: null, stillCurrent: true);

        // Act
        bowler.RecordSoftwareAddressWritten("NEW TEXT", replacedText: null, stillCurrent: true);

        // Assert
        bowler.SoftwarePreviousAddressText.ShouldBe("OLD TEXT");
    }

    [Fact(DisplayName = "RecordSoftwareAddressWritten should keep the status when the written text is out of date")]
    public void RecordSoftwareAddressWritten_ShouldKeepStatus_WhenNotCurrent()
    {
        // Arrange
        var bowler = BowlerFactory.Create(softwareAddressStatus: SoftwareAddressStatus.Pending);

        // Act
        bowler.RecordSoftwareAddressWritten("NEW TEXT", replacedText: null, stillCurrent: false);

        // Assert
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Pending);
    }

    [Theory(DisplayName = "Each send outcome method should set its status and time")]
    [InlineData("Failed", TestDisplayName = "Failed")]
    [InlineData("TooLong", TestDisplayName = "Too long")]
    [InlineData("ChangedInSoftware", TestDisplayName = "Changed in the software")]
    public void MarkSoftwareSend_ShouldSetStatusAndTime(string statusName)
    {
        // Arrange
        var status = SoftwareAddressStatus.FromName(statusName);
        var bowler = BowlerFactory.Create(address: VerifiedUsAddress());
        Action<DateTimeOffset> mark = statusName switch
        {
            "Failed" => bowler.MarkSoftwareSendFailed,
            "TooLong" => bowler.MarkSoftwareSendTooLong,
            _ => bowler.MarkSoftwareSendChangedInSoftware
        };

        // Act
        mark(Now);

        // Assert
        bowler.SoftwareAddressStatus.ShouldBe(status);
        bowler.SoftwareAddressStatusAt.ShouldBe(Now);
    }

    [Fact(DisplayName = "ClearSoftwareAddressStatus should clear the status and time only")]
    public void ClearSoftwareAddressStatus_ShouldClearStatusOnly()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            softwareAddressStatus: SoftwareAddressStatus.Failed, softwarePreviousAddressText: "OLD TEXT");

        // Act
        bowler.ClearSoftwareAddressStatus();

        // Assert
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
        bowler.SoftwarePreviousAddressText.ShouldBe("OLD TEXT");
    }

    [Fact(DisplayName = "ClearSoftwarePreviousAddressText should forget the replaced text only")]
    public void ClearSoftwarePreviousAddressText_ShouldClearPreviousTextOnly()
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            softwareAddressStatus: SoftwareAddressStatus.Failed, softwarePreviousAddressText: "OLD TEXT");

        // Act
        bowler.ClearSoftwarePreviousAddressText();

        // Assert
        bowler.SoftwarePreviousAddressText.ShouldBeNull();
        bowler.SoftwareAddressStatus.ShouldBe(SoftwareAddressStatus.Failed);
    }

    [Theory(DisplayName = "IsNotSentToSoftware should count finished failures and stale pending sends")]
    [InlineData(null, 0, false, TestDisplayName = "Nothing outstanding")]
    [InlineData("Pending", 30, false, TestDisplayName = "Fresh pending")]
    [InlineData("Pending", 61, true, TestDisplayName = "Stale pending")]
    [InlineData("Failed", 0, true, TestDisplayName = "Failed")]
    [InlineData("TooLong", 0, true, TestDisplayName = "Too long")]
    [InlineData("ChangedInSoftware", 0, true, TestDisplayName = "Changed in the software")]
    public void IsNotSentToSoftware_ShouldFollowStatusAndAge(string? statusName, int ageInMinutes, bool expected)
    {
        // Arrange
        var status = statusName is null ? null : SoftwareAddressStatus.FromName(statusName);
        DateTimeOffset? statusAt = status is null ? null : Now.AddMinutes(-ageInMinutes);

        // Act
        var result = Bowler.IsNotSentToSoftware(status, statusAt, Now);

        // Assert
        result.ShouldBe(expected);
    }
}