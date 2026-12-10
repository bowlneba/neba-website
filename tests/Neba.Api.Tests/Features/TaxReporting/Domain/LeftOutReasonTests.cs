using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class LeftOutReasonTests
{
    [Fact(DisplayName = "LeftOutReason should hold Deceased and OutsideUnitedStates only")]
    public void LeftOutReason_ShouldHoldTwoReasons()
    {
        // Arrange & Act
        var names = LeftOutReason.List.Select(r => r.Name);

        // Assert
        names.ShouldBe([LeftOutReasonValues.Deceased, LeftOutReasonValues.OutsideUnitedStates]);
    }
}
