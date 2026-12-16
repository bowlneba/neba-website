using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.DiscardTaxReturnDrafts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.DiscardTaxReturnDrafts;

[UnitTest]
[Component("TaxReporting")]
public sealed class DiscardTaxReturnDraftsRequestValidatorTests
{
    [Theory(DisplayName = "A bad year or form should be refused")]
    [InlineData(1900, "1099-misc", "DiscardTaxReturnDraftsRequest.YearInvalid", TestDisplayName = "Year")]
    [InlineData(2026, "1099-nec", "DiscardTaxReturnDraftsRequest.FormInvalid", TestDisplayName = "Form")]
    public void Validate_ShouldRefuse(int year, string form, string code)
    {
        // Arrange
        var request = new DiscardTaxReturnDraftsRequest { Year = year, Form = form };

        // Act
        var result = new DiscardTaxReturnDraftsRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
}
