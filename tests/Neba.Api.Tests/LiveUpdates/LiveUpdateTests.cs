using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.LiveUpdates;

namespace Neba.Api.Tests.LiveUpdates;

[UnitTest]
[Component("LiveUpdates")]
public sealed class LiveUpdateTests
{
    [Fact(DisplayName = "A payload should read back as the update it was made from")]
    public void FromPayload_ShouldReturnSameUpdate_WhenPayloadCameFromToPayload()
    {
        // Arrange
        var update = LiveUpdateFactory.Create();

        // Act
        var result = LiveUpdate.FromPayload(update.ToPayload());

        // Assert
        result.ShouldBe(update);
    }

    [Theory(DisplayName = "A payload that is not ours should read as nothing")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("junk", TestDisplayName = "No separator")]
    [InlineData("01JX0000000000000000000001:", TestDisplayName = "Empty kind")]
    [InlineData("not-an-id:lanes", TestDisplayName = "Bad ID")]
    [InlineData("01JX0000000000000000000001:lanes:more", TestDisplayName = "Too many parts")]
    public void FromPayload_ShouldReturnNull_WhenPayloadIsNotOurs(string payload)
    {
        // Arrange

        // Act
        var result = LiveUpdate.FromPayload(payload);

        // Assert
        result.ShouldBeNull();
    }
}
