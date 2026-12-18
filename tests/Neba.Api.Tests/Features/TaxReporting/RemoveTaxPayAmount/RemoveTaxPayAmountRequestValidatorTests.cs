using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.RemoveTaxPayAmount;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.RemoveTaxPayAmount;

[UnitTest]
[Component("TaxReporting")]
public sealed class RemoveTaxPayAmountRequestValidatorTests
{
    private readonly RemoveTaxPayAmountRequestValidator _validator = new();

    [Fact(DisplayName = "The default request should pass")]
    public async Task Validate_ShouldPass_ForValidRequest()
    {
        // Arrange
        var request = RemoveTaxPayAmountRequestFactory.Create();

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
        var request = RemoveTaxPayAmountRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Year).WithErrorCode("RemoveTaxPayAmountRequest.YearInvalid");
    }

    [Theory(DisplayName = "A bowler ID that is not a ULID should fail")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("not-a-ulid", TestDisplayName = "Not a ULID")]
    public async Task Validate_ShouldFail_ForBadBowlerId(string bowlerId)
    {
        // Arrange
        var request = RemoveTaxPayAmountRequestFactory.Create(bowlerId: bowlerId);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.BowlerId);
    }

    [Fact(DisplayName = "A missing version should fail")]
    public async Task Validate_ShouldFail_WithoutVersion()
    {
        // Arrange
        var request = RemoveTaxPayAmountRequestFactory.Create(withoutVersion: true);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Version).WithErrorCode("RemoveTaxPayAmountRequest.VersionRequired");
    }
}
