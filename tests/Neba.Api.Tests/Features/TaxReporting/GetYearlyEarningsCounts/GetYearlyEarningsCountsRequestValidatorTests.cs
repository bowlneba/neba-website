using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.GetYearlyEarningsCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetYearlyEarningsCounts;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetYearlyEarningsCountsRequestValidatorTests
{
    private readonly GetYearlyEarningsCountsRequestValidator _validator = new();

    [Theory(DisplayName = "A year outside 2000 to 2100 should fail")]
    [InlineData(1999, TestDisplayName = "1999")]
    [InlineData(2101, TestDisplayName = "2101")]
    public async Task Validate_ShouldFail_ForYearOutsideRange(int year)
    {
        // Arrange
        var request = GetYearlyEarningsCountsRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Year).WithErrorCode("GetYearlyEarningsCountsRequest.YearInvalid");
    }

    [Theory(DisplayName = "The limits themselves should pass")]
    [InlineData(2000, TestDisplayName = "2000")]
    [InlineData(2100, TestDisplayName = "2100")]
    public async Task Validate_ShouldPass_ForTheLimits(int year)
    {
        // Arrange
        var request = GetYearlyEarningsCountsRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
