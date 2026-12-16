using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.GetTaxFiling;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxFiling;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxFilingRequestValidatorTests
{
    [Theory(DisplayName = "The ID must be a ULID")]
    [InlineData("01000000000000000000000004", true, TestDisplayName = "ULID")]
    [InlineData("nope", false, TestDisplayName = "Not a ULID")]
    public void Validate_ShouldCheckId(string id, bool valid)
    {
        // Arrange
        var request = new GetTaxFilingRequest { Id = id };

        // Act
        var result = new GetTaxFilingRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
