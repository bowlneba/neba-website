using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.CheckAllUnverifiedTins;

[UnitTest]
[Component("TaxReporting")]
public sealed class CheckAllUnverifiedTinsRequestValidatorTests
{
    private readonly CheckAllUnverifiedTinsRequestValidator _validator = new();

    [Theory(DisplayName = "A year within 2000 to 2100 should pass")]
    [InlineData(2000, TestDisplayName = "First year")]
    [InlineData(2026, TestDisplayName = "A tax year")]
    [InlineData(2100, TestDisplayName = "Last year")]
    public void Validate_ShouldPass_WhenYearInRange(int year)
    {
        // Arrange
        var request = new CheckAllUnverifiedTinsRequest { Year = year };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A year outside 2000 to 2100 should fail with the request's own code")]
    [InlineData(1999, TestDisplayName = "Too early")]
    [InlineData(2101, TestDisplayName = "Too late")]
    public void Validate_ShouldFail_WhenYearOutOfRange(int year)
    {
        // Arrange
        var request = new CheckAllUnverifiedTinsRequest { Year = year };

        // Act
        var result = _validator.TestValidate(request);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Year)
            .WithErrorCode("CheckAllUnverifiedTinsRequest.YearInvalid");
    }
}