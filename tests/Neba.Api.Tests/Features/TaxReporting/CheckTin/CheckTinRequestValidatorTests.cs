using Neba.Api.Features.TaxReporting.CheckTin;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.CheckTin;

[UnitTest]
[Component("TaxReporting")]
public sealed class CheckTinRequestValidatorTests
{
    private readonly CheckTinRequestValidator _validator = new();

    [Fact(DisplayName = "A good request should pass")]
    public void Validate_ShouldPass_WhenWellFormed()
    {
        // Arrange
        var request = new CheckTinRequest { BowlerId = "01JSTX1234567890ABCDEFGHJK" };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "A bad value should be refused with its code")]
    public void Validate_ShouldFail_WhenBad()
    {
        // Arrange
        var request = new CheckTinRequest { BowlerId = "nope" };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("CheckTinRequest.BowlerIdInvalid");
    }
}
