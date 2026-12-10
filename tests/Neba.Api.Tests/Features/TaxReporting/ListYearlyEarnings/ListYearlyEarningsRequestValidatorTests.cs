using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.ListYearlyEarnings;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.ListYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class ListYearlyEarningsRequestValidatorTests
{
    private readonly ListYearlyEarningsRequestValidator _validator = new();

    [Theory(DisplayName = "Every known filter should pass")]
    [InlineData("all", TestDisplayName = "All")]
    [InlineData("atOrOver", TestDisplayName = "At or over")]
    [InlineData("atOrOverNoSsn", TestDisplayName = "At or over, no SSN")]
    [InlineData("leftOut", TestDisplayName = "Left out")]
    public async Task Validate_ShouldPass_ForKnownFilters(string filter)
    {
        // Arrange
        var request = ListYearlyEarningsRequestFactory.Create();
        request.Filter = filter;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A bad year, filter, page or page size should fail")]
    [InlineData(1999, "all", 1, 25, "ListYearlyEarningsRequest.YearInvalid", TestDisplayName = "Year before 2000")]
    [InlineData(2101, "all", 1, 25, "ListYearlyEarningsRequest.YearInvalid", TestDisplayName = "Year after 2100")]
    [InlineData(2026, "nope", 1, 25, "ListYearlyEarningsRequest.FilterInvalid", TestDisplayName = "Unknown filter")]
    [InlineData(2026, "AtOrOver", 1, 25, "ListYearlyEarningsRequest.FilterInvalid", TestDisplayName = "Filter in the wrong case")]
    [InlineData(2026, "all", 0, 25, "ListYearlyEarningsRequest.PageInvalid", TestDisplayName = "Page zero")]
    [InlineData(2026, "all", 1, 0, "ListYearlyEarningsRequest.PageSizeInvalid", TestDisplayName = "Page size zero")]
    [InlineData(2026, "all", 1, 101, "ListYearlyEarningsRequest.PageSizeInvalid", TestDisplayName = "Page size over 100")]
    public async Task Validate_ShouldFail(int year, string filter, int page, int pageSize, string errorCode)
    {
        // Arrange
        var request = ListYearlyEarningsRequestFactory.Create(year: year, page: page, pageSize: pageSize);
        request.Filter = filter;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }

    [Theory(DisplayName = "The limits themselves should pass")]
    [InlineData(2000, 1, TestDisplayName = "First year, smallest page")]
    [InlineData(2100, 100, TestDisplayName = "Last year, largest page")]
    public async Task Validate_ShouldPass_AtTheLimits(int year, int pageSize)
    {
        // Arrange
        var request = ListYearlyEarningsRequestFactory.Create(year: year, pageSize: pageSize);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
