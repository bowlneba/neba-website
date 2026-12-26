using Neba.Api.Contracts.Tournaments.ListRegistrations;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListRegistrations;

// Age, gender, birth date, contact details and how anyone paid are never sent, so a new field fails here
// until someone decides staff should get it.
[UnitTest]
[Component("Tournaments")]
public sealed class ListRegistrationsExposureTests
{
    [Theory(DisplayName = "Each response type should hold only the agreed properties")]
    [InlineData(typeof(SquadRegistrationsResponse), "Registrations,LanePairs,AllPairsKnown,SideCuts", TestDisplayName = "Squad")]
    [InlineData(typeof(RegistrationResponse), "RegistrationId,BowlerId,BowlerName,Status,LaneNumber,SpotLetter,BoughtMembership,IsReentry,HallOfFame,SideCutId,SideCutUnknown", TestDisplayName = "Registration")]
    [InlineData(typeof(LanePairResponse), "FirstLane,MaxBowlers", TestDisplayName = "Lane pair")]
    public void ResponseType_ShouldExposeOnlyAgreedProperties(Type responseType, string expected)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(responseType);
        ArgumentNullException.ThrowIfNull(expected);

        // Act
        var properties = responseType.GetProperties().Select(property => property.Name);

        // Assert
        properties.ShouldBe(expected.Split(','), ignoreOrder: true);
    }
}