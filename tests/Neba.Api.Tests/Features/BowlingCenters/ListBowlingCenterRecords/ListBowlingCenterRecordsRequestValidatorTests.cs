using FluentValidation.TestHelper;

using Neba.Api.Features.BowlingCenters.ListBowlingCenterRecords;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.ListBowlingCenterRecords;

[UnitTest]
[Component("BowlingCenters")]
public sealed class ListBowlingCenterRecordsRequestValidatorTests
{
    private readonly ListBowlingCenterRecordsRequestValidator _validator = new();

    [Theory(DisplayName = "A long search or a bad page or page size should fail")]
    [InlineData(101, 1, 25, "ListBowlingCenterRecordsRequest.SearchTooLong", TestDisplayName = "Long search")]
    [InlineData(0, 0, 25, "ListBowlingCenterRecordsRequest.PageInvalid", TestDisplayName = "Page zero")]
    [InlineData(0, 1, 0, "ListBowlingCenterRecordsRequest.PageSizeInvalid", TestDisplayName = "Page size zero")]
    [InlineData(0, 1, 101, "ListBowlingCenterRecordsRequest.PageSizeInvalid", TestDisplayName = "Page size over 100")]
    public async Task Validate_ShouldFail(int searchLength, int page, int pageSize, string errorCode)
    {
        // Arrange
        var request = ListBowlingCenterRecordsRequestFactory.Create(
            search: new string('a', searchLength), page: page, pageSize: pageSize);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }

    [Theory(DisplayName = "The limits themselves should pass")]
    [InlineData(100, 1, TestDisplayName = "Longest search, smallest page")]
    [InlineData(0, 100, TestDisplayName = "Empty search, largest page")]
    public async Task Validate_ShouldPass_AtTheLimits(int searchLength, int pageSize)
    {
        // Arrange
        var request = ListBowlingCenterRecordsRequestFactory.Create(
            search: new string('a', searchLength), pageSize: pageSize);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
