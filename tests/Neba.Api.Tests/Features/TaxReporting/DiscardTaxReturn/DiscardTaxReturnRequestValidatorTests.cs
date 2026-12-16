using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.DiscardTaxReturn;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.DiscardTaxReturn;

[UnitTest]
[Component("TaxReporting")]
public sealed class DiscardTaxReturnRequestValidatorTests
{
    [Theory(DisplayName = "The ID must be a ULID")]
    [InlineData("01000000000000000000000003", true, TestDisplayName = "ULID")]
    [InlineData("nope", false, TestDisplayName = "Not a ULID")]
    public void Validate_ShouldCheckId(string id, bool valid)
    {
        // Arrange
        var request = new DiscardTaxReturnRequest { Id = id };

        // Act
        var result = new DiscardTaxReturnRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
