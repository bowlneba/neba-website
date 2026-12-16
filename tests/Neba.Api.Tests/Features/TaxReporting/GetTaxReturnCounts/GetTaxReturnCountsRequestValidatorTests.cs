using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.GetTaxReturnCounts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxReturnCounts;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetTaxReturnCountsRequestValidatorTests
{
    [Fact(DisplayName = "A known year and form should pass")]
    public void Validate_ShouldPass()
    {
        // Arrange
        var request = new GetTaxReturnCountsRequest { Year = 2026, Form = "1099-misc" };

        // Act
        var result = new GetTaxReturnCountsRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "A bad year or form should be refused")]
    [InlineData(1900, "1099-misc", "GetTaxReturnCountsRequest.YearInvalid", TestDisplayName = "Year")]
    [InlineData(2026, "1099-nec", "GetTaxReturnCountsRequest.FormInvalid", TestDisplayName = "Form")]
    public void Validate_ShouldRefuse(int year, string form, string code)
    {
        // Arrange
        var request = new GetTaxReturnCountsRequest { Year = year, Form = form };

        // Act
        var result = new GetTaxReturnCountsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
}
