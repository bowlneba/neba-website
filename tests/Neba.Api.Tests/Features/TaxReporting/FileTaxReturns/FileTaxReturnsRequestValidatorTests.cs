using FluentValidation.TestHelper;

using Neba.Api.Contracts.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.FileTaxReturns;

[UnitTest]
[Component("TaxReporting")]
public sealed class FileTaxReturnsRequestValidatorTests
{
    private static FileTaxReturnsRequest Request(int expected)
        => new() { Year = 2026, Form = "1099-misc", Transmission = new() { ExpectedCount = expected } };

    [Fact(DisplayName = "A count above zero should pass")]
    public void Validate_ShouldPass()
    {
        // Arrange
        var request = Request(1);

        // Act
        var result = new FileTaxReturnsRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "A count of zero or less should be refused")]
    [InlineData(0, TestDisplayName = "Zero")]
    [InlineData(-1, TestDisplayName = "Negative")]
    public void Validate_ShouldRefuseCount(int expected)
    {
        // Arrange
        var request = Request(expected);

        // Act
        var result = new FileTaxReturnsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("FileTaxReturnsRequest.ExpectedCountInvalid");
    }
}
