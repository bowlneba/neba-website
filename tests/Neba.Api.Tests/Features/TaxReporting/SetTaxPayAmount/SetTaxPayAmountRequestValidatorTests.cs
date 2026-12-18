using System.Globalization;

using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.SetTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.SetTaxPayAmount;

[UnitTest]
[Component("TaxReporting")]
public sealed class SetTaxPayAmountRequestValidatorTests
{
    private readonly SetTaxPayAmountRequestValidator _validator = new();

    [Fact(DisplayName = "The default request should pass")]
    public async Task Validate_ShouldPass_ForValidRequest()
    {
        // Arrange
        var request = SetTaxPayAmountRequestFactory.Create();

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A year outside 2000 to 2100 should fail")]
    [InlineData(1999, TestDisplayName = "1999")]
    [InlineData(2101, TestDisplayName = "2101")]
    public async Task Validate_ShouldFail_ForYearOutsideRange(int year)
    {
        // Arrange
        var request = SetTaxPayAmountRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Year).WithErrorCode("SetTaxPayAmountRequest.YearInvalid");
    }

    [Theory(DisplayName = "A bowler ID that is not a ULID should fail")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("not-a-ulid", TestDisplayName = "Not a ULID")]
    public async Task Validate_ShouldFail_ForBadBowlerId(string bowlerId)
    {
        // Arrange
        var request = SetTaxPayAmountRequestFactory.Create(bowlerId: bowlerId);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.BowlerId);
    }

    [Theory(DisplayName = "An amount that is not above zero, in whole cents and within the maximum should fail")]
    [InlineData("0", TestDisplayName = "Zero")]
    [InlineData("-1", TestDisplayName = "Negative")]
    [InlineData("0.001", TestDisplayName = "Part of a cent")]
    [InlineData("10000000.00", TestDisplayName = "Above the maximum")]
    public async Task Validate_ShouldFail_ForBadAmount(string amount)
    {
        // Arrange
        var request = SetTaxPayAmountRequestFactory.Create(amount: decimal.Parse(amount, CultureInfo.InvariantCulture));

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Pay.Amount).WithErrorCode("SetTaxPayAmountRequest.AmountInvalid");
    }

    [Theory(DisplayName = "The smallest and largest amounts should pass")]
    [InlineData("0.01", TestDisplayName = "Smallest")]
    [InlineData("9999999.99", TestDisplayName = "Largest")]
    public async Task Validate_ShouldPass_ForAmountLimits(string amount)
    {
        // Arrange
        var request = SetTaxPayAmountRequestFactory.Create(amount: decimal.Parse(amount, CultureInfo.InvariantCulture));

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

#nullable disable
    [Fact(DisplayName = "A missing Pay should fail")]
    public async Task Validate_ShouldFail_WhenPayIsNull()
    {
        // Arrange
        var request = SetTaxPayAmountRequestFactory.Create() with { Pay = null };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Pay).WithErrorCode("SetTaxPayAmountRequest.PayRequired");
    }
#nullable enable
}