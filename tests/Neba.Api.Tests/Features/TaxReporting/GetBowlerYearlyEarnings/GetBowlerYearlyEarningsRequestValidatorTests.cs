using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.GetBowlerYearlyEarnings;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetBowlerYearlyEarnings;

[UnitTest]
[Component("TaxReporting")]
public sealed class GetBowlerYearlyEarningsRequestValidatorTests
{
    private readonly GetBowlerYearlyEarningsRequestValidator _validator = new();

    [Theory(DisplayName = "A year outside 2000 to 2100 should fail")]
    [InlineData(1999, TestDisplayName = "1999")]
    [InlineData(2101, TestDisplayName = "2101")]
    public async Task Validate_ShouldFail_ForYearOutsideRange(int year)
    {
        // Arrange
        var request = GetBowlerYearlyEarningsRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Year).WithErrorCode("GetBowlerYearlyEarningsRequest.YearInvalid");
    }

    [Theory(DisplayName = "The limits themselves should pass")]
    [InlineData(2000, TestDisplayName = "2000")]
    [InlineData(2100, TestDisplayName = "2100")]
    public async Task Validate_ShouldPass_ForTheLimits(int year)
    {
        // Arrange
        var request = GetBowlerYearlyEarningsRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A bowler id that is not a ULID should fail")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("01JSTX1234567890ABCDEFGHJ", TestDisplayName = "25 characters")]
    [InlineData("01JSTX1234567890ABCDEFGHIU", TestDisplayName = "Contains U")]
    public async Task Validate_ShouldFail_ForBadBowlerId(string bowlerId)
    {
        // Arrange
        var request = GetBowlerYearlyEarningsRequestFactory.Create();
        request.BowlerId = bowlerId;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.BowlerId).WithErrorCode("GetBowlerYearlyEarningsRequest.BowlerIdInvalid");
    }
}
