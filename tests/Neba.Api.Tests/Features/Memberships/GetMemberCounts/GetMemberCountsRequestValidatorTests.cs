using FluentValidation.TestHelper;

using Neba.Api.Contracts.Memberships;
using Neba.Api.Features.Memberships.GetMemberCounts;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships.GetMemberCounts;

[UnitTest]
[Component("Memberships")]
public sealed class GetMemberCountsRequestValidatorTests
{
    private readonly GetMemberCountsRequestValidator _validator = new();

    [Theory(DisplayName = "A year within the bounds should pass")]
    [InlineData(1900, TestDisplayName = "First year")]
    [InlineData(2100, TestDisplayName = "Last year")]
    public async Task Validate_ShouldPass_ForYearsInBounds(int year)
    {
        // Arrange
        var request = new GetMemberCountsRequest { Year = year };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact(DisplayName = "Every yearly type should be accepted as excluded")]
    public async Task Validate_ShouldPass_ForYearlyTypes()
    {
        // Arrange
        var request = new GetMemberCountsRequest
        {
            Year = 2026,
            ExcludeType = [.. MembershipType.List.Where(type => type.Kind == MembershipKind.Yearly).Select(type => type.Value)]
        };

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
        var request = new GetMemberCountsRequest { Year = year };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("GetMemberCountsRequest.YearInvalid");
    }

    [Theory(DisplayName = "A code that is not a yearly type should fail")]
    [InlineData("GUEST", TestDisplayName = "A temporary type")]
    [InlineData("nope", TestDisplayName = "An unknown code")]
    public async Task Validate_ShouldFail_ForOtherCodes(string code)
    {
        // Arrange
        var request = new GetMemberCountsRequest
        {
            Year = 2026,
            ExcludeType = [code == "GUEST" ? MembershipType.Guest.Value : code]
        };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("GetMemberCountsRequest.ExcludeTypeInvalid");
    }
}
