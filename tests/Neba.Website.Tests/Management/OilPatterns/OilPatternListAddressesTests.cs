using Neba.TestFactory.Attributes;
using Neba.Website.Server.Management.Seasons.OilPatterns;

namespace Neba.Website.Tests.Management.OilPatterns;

[UnitTest]
[Component("Website.Management.OilPatterns")]
public sealed class OilPatternListAddressesTests
{
    private static readonly OilPatternListQuery First = new() { Search = "ty" };
    private static readonly OilPatternListQuery Second = new() { Search = "typh" };

    [Fact(DisplayName = "An address that a later request replaced should not be taken")]
    public void Arrive_ShouldRefuseStaleAddress()
    {
        // Arrange
        var addresses = new OilPatternListAddresses();
        addresses.Send(First);
        addresses.Send(Second);

        // Act
        var first = addresses.Arrive(First);
        var second = addresses.Arrive(Second);

        // Assert
        first.ShouldBeFalse();
        second.ShouldBeTrue();
    }

    [Fact(DisplayName = "An address the page did not ask for should be taken")]
    public void Arrive_ShouldTakeOutsideAddress()
    {
        // Arrange
        var addresses = new OilPatternListAddresses();
        addresses.Send(First);

        // Act
        var back = addresses.Arrive(new OilPatternListQuery());
        var later = addresses.Arrive(First);

        // Assert
        back.ShouldBeTrue();
        later.ShouldBeTrue();
    }
}
