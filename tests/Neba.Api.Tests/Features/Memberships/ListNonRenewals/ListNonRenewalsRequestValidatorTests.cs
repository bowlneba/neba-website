using FluentValidation.TestHelper;

using Neba.Api.Features.Memberships.ListNonRenewals;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.Memberships.ListNonRenewals;

[UnitTest]
[Component("Memberships")]
public sealed class ListNonRenewalsRequestValidatorTests
{
    private readonly ListNonRenewalsRequestValidator _validator = new();

    [Fact(DisplayName = "A year with the default page should pass")]
    public async Task Validate_ShouldPass_ForDefaults()
    {
        // Arrange
        var request = new ListNonRenewalsRequest { Year = 2026 };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "A bad year, page or page size should fail")]
    [InlineData(1899, 1, 25, "ListNonRenewalsRequest.YearInvalid", TestDisplayName = "Year before 1900")]
    [InlineData(2101, 1, 25, "ListNonRenewalsRequest.YearInvalid", TestDisplayName = "Year after 2100")]
    [InlineData(2026, 0, 25, "ListNonRenewalsRequest.PageInvalid", TestDisplayName = "Page zero")]
    [InlineData(2026, 21474837, 100, "ListNonRenewalsRequest.PageInvalid", TestDisplayName = "Page too large")]
    [InlineData(2026, 1, 0, "ListNonRenewalsRequest.PageSizeInvalid", TestDisplayName = "Page size zero")]
    [InlineData(2026, 1, 101, "ListNonRenewalsRequest.PageSizeInvalid", TestDisplayName = "Page size over 100")]
    public async Task Validate_ShouldFail(int year, int page, int pageSize, string errorCode)
    {
        // Arrange
        var request = new ListNonRenewalsRequest { Year = year, Page = page, PageSize = pageSize };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }
}