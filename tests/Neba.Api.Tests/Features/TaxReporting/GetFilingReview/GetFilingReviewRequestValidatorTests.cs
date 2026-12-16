using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.GetFilingReview;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.GetFilingReview;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetFilingReviewRequestValidatorTests
{
    [Fact(DisplayName = "A known year and form should pass")]
    public void Validate_ShouldPass()
    {
        // Arrange
        var request = new GetFilingReviewRequest { Year = 2026, Form = "1099-misc" };

        // Act
        var result = new GetFilingReviewRequestValidator().TestValidate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "A bad year or form should be refused")]
    [InlineData(1900, "1099-misc", "GetFilingReviewRequest.YearInvalid", TestDisplayName = "Year")]
    [InlineData(2026, "1099-nec", "GetFilingReviewRequest.FormInvalid", TestDisplayName = "Form")]
    public void Validate_ShouldRefuse(int year, string form, string code)
    {
        // Arrange
        var request = new GetFilingReviewRequest { Year = year, Form = form };

        // Act
        var result = new GetFilingReviewRequestValidator().TestValidate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(code);
    }
}
