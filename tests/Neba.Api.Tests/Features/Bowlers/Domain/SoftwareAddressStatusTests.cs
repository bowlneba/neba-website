using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Bowlers.Domain;

[UnitTest]
[Component("Bowlers")]
public sealed class SoftwareAddressStatusTests
{
    [Theory(DisplayName = "Each status should keep its stored value and name")]
    [InlineData(1, "Pending", TestDisplayName = "Pending")]
    [InlineData(2, "Failed", TestDisplayName = "Failed")]
    [InlineData(3, "TooLong", TestDisplayName = "TooLong")]
    [InlineData(4, "ChangedInSoftware", TestDisplayName = "ChangedInSoftware")]
    public void FromValue_ShouldReturnPinnedName(int value, string name)
    {
        // Arrange

        // Act
        var status = SoftwareAddressStatus.FromValue(value);

        // Assert
        status.Name.ShouldBe(name);
    }

    [Fact(DisplayName = "There should be four statuses")]
    public void List_ShouldHoldFourStatuses()
    {
        // Arrange

        // Act
        var count = SoftwareAddressStatus.List.Count;

        // Assert
        count.ShouldBe(4);
    }
}
