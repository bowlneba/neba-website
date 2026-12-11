using FluentValidation.TestHelper;

using Neba.Api.Features.Memberships.GetFirstSeasonCounts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships.GetFirstSeasonCounts;

[UnitTest]
[Component("Memberships")]
public sealed class GetFirstSeasonCountsRequestValidatorTests
{
    private readonly GetFirstSeasonCountsRequestValidator _validator = new();

    [Theory(DisplayName = "A year within the bounds should pass")]
    [InlineData(1900, TestDisplayName = "First year")]
    [InlineData(2100, TestDisplayName = "Last year")]
    public async Task Validate_ShouldPass_ForYearsInBounds(int year)
    {
        // Arrange
        var request = new GetFirstSeasonCountsRequest { Year = year };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A year outside the bounds should fail")]
    [InlineData(1899, TestDisplayName = "Before 1900")]
    [InlineData(2101, TestDisplayName = "After 2100")]
    public async Task Validate_ShouldFail_ForYearsOutOfBounds(int year)
    {
        // Arrange
        var request = new GetFirstSeasonCountsRequest { Year = year };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("GetFirstSeasonCountsRequest.YearInvalid");
    }
}
