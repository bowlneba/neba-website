using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class BowlerSoftwareSendGuardTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);

    [Theory(DisplayName = "A failed send should not be retried for a bowler the Software cannot take")]
    [InlineData("Canada", TestDisplayName = "Not a US address")]
    [InlineData("NoCoordinates", TestDisplayName = "Not verified")]
    [InlineData("NotInSoftware", TestDisplayName = "Not in the Software")]
    public void RetrySoftwareSend_ShouldRefuse_WhenTheSoftwareCannotTakeIt(string state)
    {
        // Arrange
        var bowler = BowlerFactory.Create(
            legacyId: state == "NotInSoftware" ? null : BowlerFactory.ValidSoftwareLegacyId,
            address: state switch
            {
                "Canada" => AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates),
                "NoCoordinates" => AddressFactory.CreateUsAddress(),
                _ => AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates)
            });
        bowler.MarkSoftwareSendFailed(Now);

        // Act
        var result = bowler.RetrySoftwareSend(writeBackAvailable: true, Now);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.AddressSendNotRetryable);
        bowler.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A deceased bowler's send should not be retried")]
    public void RetrySoftwareSend_ShouldSayNotFound_WhenDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(softwareAddressStatus: SoftwareAddressStatus.Failed, isDeceased: true);

        // Act
        var result = bowler.RetrySoftwareSend(writeBackAvailable: true, Now);

        // Assert
        result.FirstError.ShouldBe(BowlerErrors.NotFound(bowler.Id));
        bowler.DomainEvents.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A write recorded after a bowler died should change nothing")]
    public void RecordSoftwareAddressWritten_ShouldDoNothing_WhenDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        bowler.RecordSoftwareAddressWritten(BowlerFactory.ValidWrittenAddressText, replacedText: null, stillCurrent: true);

        // Assert
        bowler.LegacyAddressText.ShouldBeNull();
        bowler.SoftwarePreviousAddressText.ShouldBeNull();
    }

    [Fact(DisplayName = "A send status should not be set on a deceased bowler")]
    public void MarkSoftwareSendFailed_ShouldDoNothing_WhenDeceased()
    {
        // Arrange
        var bowler = BowlerFactory.Create(isDeceased: true);

        // Act
        bowler.MarkSoftwareSendFailed(Now);

        // Assert
        bowler.SoftwareAddressStatus.ShouldBeNull();
        bowler.SoftwareAddressStatusAt.ShouldBeNull();
    }
}
