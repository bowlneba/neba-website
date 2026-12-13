using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.GetTaxProfile;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxProfile;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxProfileRequestValidatorTests
{
    private readonly GetTaxProfileRequestValidator _validator = new();

    [Fact(DisplayName = "A ULID should pass")]
    public void Validate_ShouldPass_WhenUlid()
    {
        // Arrange
        var request = new GetTaxProfileRequest { BowlerId = BowlerId.New().Value.ToString() };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Anything else should be refused with its code")]
    public void Validate_ShouldFail_WhenNotUlid()
    {
        // Arrange
        var request = new GetTaxProfileRequest { BowlerId = "not-an-id" };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("GetTaxProfileRequest.BowlerIdInvalid");
    }
}
