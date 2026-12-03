using ErrorOr;

using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.TestFactory.AddressLookups;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Management;
using Neba.Website.Server.Management.AddressChecking;

namespace Neba.Website.Tests.Management.AddressChecking;

[UnitTest]
[Component("Website.Management.AddressChecking")]
public sealed class AddressLookupStateTests
{
    [Fact(DisplayName = "A refused lookup should keep the API's reason")]
    public void From_ShouldBeRejectedWithReason_WhenInputWasRefused()
    {
        // Arrange
        ErrorOr<LookUpAddressResponse> result = Error.Validation("Address.Street", "Enter a street.");

        // Act
        var state = AddressLookupState.From(result);

        // Assert
        state.Status.ShouldBe(AddressLookupStatus.Rejected);
        state.Message.ShouldBe("Enter a street.");
    }

    [Theory(DisplayName = "Any other failure should read as the lookup being unavailable")]
    [InlineData(ErrorType.Failure, TestDisplayName = "Failure")]
    [InlineData(ErrorType.Unexpected, TestDisplayName = "Unexpected")]
    [InlineData(ErrorType.Conflict, TestDisplayName = "Conflict")]
    public void From_ShouldBeUnavailable_WhenCallFailed(ErrorType type)
    {
        // Arrange
        ErrorOr<LookUpAddressResponse> result = Error.Custom((int)type, "Lookup", "No answer.");

        // Act
        var state = AddressLookupState.From(result);

        // Assert
        state.Status.ShouldBe(AddressLookupStatus.Unavailable);
        state.Message.ShouldBeNull();
    }

    [Theory(DisplayName = "An answer should be completed or unavailable as the API says")]
    [InlineData(true, AddressLookupStatus.Completed, TestDisplayName = "Available")]
    [InlineData(false, AddressLookupStatus.Unavailable, TestDisplayName = "Map service down")]
    public void From_ShouldFollowAvailability_WhenCallSucceeded(bool isAvailable, AddressLookupStatus expected)
    {
        // Arrange
        ErrorOr<LookUpAddressResponse> result = LookUpAddressResponseFactory.Create(isAvailable: isAvailable);

        // Act
        var state = AddressLookupState.From(result);

        // Assert
        state.Status.ShouldBe(expected);
    }

    [Theory(DisplayName = "A completed lookup should announce how many matches it found")]
    [InlineData(0, "No matches", TestDisplayName = "None")]
    [InlineData(1, "1 possible match", TestDisplayName = "One")]
    [InlineData(2, "2 possible matches", TestDisplayName = "Two")]
    public void Announcement_ShouldCountMatches_WhenCompleted(int count, string expected)
    {
        // Arrange
        var state = AddressLookupStateFactory.Create(matches: AddressMatchResponseFactory.Bogus(count));

        // Act
        var announcement = state.Announcement;

        // Assert
        announcement.ShouldBe(expected);
    }

    [Theory(DisplayName = "A lookup that has not completed should announce nothing")]
    [InlineData(AddressLookupStatus.NotRun, TestDisplayName = "Not run")]
    [InlineData(AddressLookupStatus.Running, TestDisplayName = "Running")]
    [InlineData(AddressLookupStatus.Unavailable, TestDisplayName = "Unavailable")]
    [InlineData(AddressLookupStatus.Rejected, TestDisplayName = "Rejected")]
    public void Announcement_ShouldBeEmpty_WhenNotCompleted(AddressLookupStatus status)
    {
        // Arrange
        var state = AddressLookupStateFactory.Create(status: status);

        // Act
        var announcement = state.Announcement;

        // Assert
        announcement.ShouldBeEmpty();
    }
}
