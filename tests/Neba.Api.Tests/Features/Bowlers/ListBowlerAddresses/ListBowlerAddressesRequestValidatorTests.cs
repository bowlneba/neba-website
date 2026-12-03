using FluentValidation.TestHelper;

using Neba.Api.Features.Bowlers.ListBowlerAddresses;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;

namespace Neba.Api.Tests.Features.Bowlers.ListBowlerAddresses;

[UnitTest]
[Component("Bowlers")]
public sealed class ListBowlerAddressesRequestValidatorTests
{
    private readonly ListBowlerAddressesRequestValidator _validator = new();

    [Theory(DisplayName = "Every known filter should pass")]
    [InlineData("unverified", TestDisplayName = "Unverified")]
    [InlineData("noAddress", TestDisplayName = "No address")]
    [InlineData("cannotBeVerified", TestDisplayName = "Cannot be verified")]
    [InlineData("notSent", TestDisplayName = "Not sent")]
    [InlineData("verified", TestDisplayName = "Verified")]
    [InlineData("all", TestDisplayName = "All")]
    public async Task Validate_ShouldPass_ForKnownFilters(string filter)
    {
        // Arrange
        var request = ListBowlerAddressesRequestFactory.Create();
        request.Filter = filter;

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A bad filter, search, page or page size should fail")]
    [InlineData("nope", 0, 1, 25, "ListBowlerAddressesRequest.FilterInvalid", TestDisplayName = "Unknown filter")]
    [InlineData("all", 101, 1, 25, "ListBowlerAddressesRequest.SearchTooLong", TestDisplayName = "Long search")]
    [InlineData("all", 0, 0, 25, "ListBowlerAddressesRequest.PageInvalid", TestDisplayName = "Page zero")]
    [InlineData("all", 0, 1, 0, "ListBowlerAddressesRequest.PageSizeInvalid", TestDisplayName = "Page size zero")]
    [InlineData("all", 0, 1, 101, "ListBowlerAddressesRequest.PageSizeInvalid", TestDisplayName = "Page size over 100")]
    public async Task Validate_ShouldFail(string filter, int searchLength, int page, int pageSize, string errorCode)
    {
        // Arrange
        var request = ListBowlerAddressesRequestFactory.Create(search: new string('a', searchLength), page: page, pageSize: pageSize);
        request.Filter = filter;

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
        var request = ListBowlerAddressesRequestFactory.Create(search: new string('a', searchLength), pageSize: pageSize);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
