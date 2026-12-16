using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.OrderMailedCopy;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.OrderMailedCopy;

[UnitTest]
[Component("TaxReporting")]
public sealed class OrderMailedCopyRequestValidatorTests
{
    [Theory(DisplayName = "Only a well formed return id should pass")]
    [InlineData("01000000000000000000000001", true, TestDisplayName = "An id")]
    [InlineData("nope", false, TestDisplayName = "Not an id")]
    [InlineData("", false, TestDisplayName = "Empty")]
    public void Validate_ShouldCheckTheId(string id, bool valid)
    {
        // Arrange
        var request = new OrderMailedCopyRequest { Id = id };

        // Act
        var result = new OrderMailedCopyRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBe(valid);
    }
}
