using Neba.Api.Contracts.Tournaments.ListSquads;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Tournaments.ListSquads;

// Anyone can read this list, so a new field fails here until someone decides it is public.
[UnitTest]
[Component("Tournaments")]
public sealed class ListSquadsExposureTests
{
    [Fact(DisplayName = "A squad should expose only its ID and start time")]
    public void ResponseType_ShouldExposeOnlyAgreedProperties()
    {
        // Arrange
        string[] expected = ["SquadId", "StartsAt"];

        // Act
        var properties = typeof(SquadResponse).GetProperties().Select(property => property.Name);

        // Assert
        properties.ShouldBe(expected, ignoreOrder: true);
    }
}
