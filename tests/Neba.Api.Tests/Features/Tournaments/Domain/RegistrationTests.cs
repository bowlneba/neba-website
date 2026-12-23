using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.Registration")]
public sealed class RegistrationTests
{
    [Fact(DisplayName = "CreateFromLegacy copies every value")]
    public void CreateFromLegacy_ShouldCopyEveryValue()
    {
        // Arrange
        var squadId = SquadId.New();
        var bowlerId = BowlerId.New();
        var lane = LaneAssignmentFactory.Create();
        var membershipId = BowlerMembershipId.New();

        // Act
        var result = Registration.CreateFromLegacy(42, squadId, bowlerId, RegistrationStatus.Paid, lane, membershipId);

        // Assert
        result.IsError.ShouldBeFalse();
        var registration = result.Value;
        registration.LegacyId.ShouldBe(42);
        registration.SquadId.ShouldBe(squadId);
        registration.BowlerId.ShouldBe(bowlerId);
        registration.Status.ShouldBe(RegistrationStatus.Paid);
        registration.LaneAssignment.ShouldBe(lane);
        registration.BowlerMembershipId.ShouldBe(membershipId);
    }

    [Theory(DisplayName = "CreateFromLegacy refuses a legacy ID that is not positive")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void CreateFromLegacy_ShouldReturnError_WhenLegacyIdIsNotPositive(int legacyId)
    {
        // Arrange

        // Act
        var result = Registration.CreateFromLegacy(
            legacyId, SquadId.New(), BowlerId.New(), RegistrationStatus.Reserved, null, null);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("Registration.LegacyId.Invalid");
    }

    [Fact(DisplayName = "UpdateFromLegacy returns false when everything matches")]
    public void UpdateFromLegacy_ShouldReturnFalse_WhenNothingChanged()
    {
        // Arrange
        var registration = RegistrationFactory.Create();

        // Act
        var changed = registration.UpdateFromLegacy(
            registration.Status, LaneAssignmentFactory.Create(), registration.BowlerMembershipId);

        // Assert
        changed.ShouldBeFalse();
    }

    [Fact(DisplayName = "UpdateFromLegacy applies a new status")]
    public void UpdateFromLegacy_ShouldReturnTrue_WhenStatusChanged()
    {
        // Arrange
        var registration = RegistrationFactory.Create(status: RegistrationStatus.Reserved);

        // Act
        var changed = registration.UpdateFromLegacy(RegistrationStatus.Paid, registration.LaneAssignment, null);

        // Assert
        changed.ShouldBeTrue();
        registration.Status.ShouldBe(RegistrationStatus.Paid);
    }

    [Fact(DisplayName = "UpdateFromLegacy applies a new lane assignment")]
    public void UpdateFromLegacy_ShouldReturnTrue_WhenLaneChanged()
    {
        // Arrange
        var registration = RegistrationFactory.Create();
        var lane = LaneAssignmentFactory.Create(laneNumber: 3, spotLetter: "B");

        // Act
        var changed = registration.UpdateFromLegacy(registration.Status, lane, null);

        // Assert
        changed.ShouldBeTrue();
        registration.LaneAssignment.ShouldBe(lane);
    }

    [Fact(DisplayName = "UpdateFromLegacy clears a lane and a membership link")]
    public void UpdateFromLegacy_ShouldReturnTrue_WhenLaneAndMembershipAreCleared()
    {
        // Arrange
        var registration = RegistrationFactory.Create(bowlerMembershipId: BowlerMembershipId.New());

        // Act
        var changed = registration.UpdateFromLegacy(registration.Status, null, null);

        // Assert
        changed.ShouldBeTrue();
        registration.LaneAssignment.ShouldBeNull();
        registration.BowlerMembershipId.ShouldBeNull();
    }

    [Fact(DisplayName = "UpdateFromLegacy applies a new membership link")]
    public void UpdateFromLegacy_ShouldReturnTrue_WhenMembershipChanged()
    {
        // Arrange
        var registration = RegistrationFactory.Create();
        var membershipId = BowlerMembershipId.New();

        // Act
        var changed = registration.UpdateFromLegacy(registration.Status, registration.LaneAssignment, membershipId);

        // Assert
        changed.ShouldBeTrue();
        registration.BowlerMembershipId.ShouldBe(membershipId);
    }
}