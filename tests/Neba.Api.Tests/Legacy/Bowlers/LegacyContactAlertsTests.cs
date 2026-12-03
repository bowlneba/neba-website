using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy.Bowlers;

[UnitTest]
[Component("Legacy")]
public sealed class LegacyContactAlertsTests
{
    [Fact(DisplayName = "Create should list only the legacy bowler id for a returned old address and say to verify again")]
    public void Create_ShouldNameOnlyTheLegacyId_ForOldAddressReturned()
    {
        // Arrange

        // Act
        var alert = LegacyContactAlerts.Create(4242, [LegacyContactProblem.OldAddressReturned]);

        // Assert
        alert.Metadata.ShouldNotBeNull();
        var field = alert.Metadata.ShouldHaveSingleItem();
        field.Key.ShouldBe("OldAddressReturned");
        field.Value.ShouldBe("4242");
        LegacyContactAlerts.Body.ShouldContain(
            "OldAddressReturned: the Software shows again an address the website had replaced");
        LegacyContactAlerts.Body.ShouldContain("verify the address again");
    }
}
