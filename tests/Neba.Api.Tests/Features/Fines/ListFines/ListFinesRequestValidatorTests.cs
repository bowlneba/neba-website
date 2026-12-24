using Neba.Api.Features.Fines.ListFines;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.ListFines;

[UnitTest]
[Component("Fines")]
public sealed class ListFinesRequestValidatorTests
{
    [Theory(DisplayName = "Validate should accept values in range")]
    [InlineData(2000, null, 1, 1, TestDisplayName = "lowest values")]
    [InlineData(2100, "Unpaid", 9, 100, TestDisplayName = "highest values")]
    [InlineData(2027, "Paid", 1, 25, TestDisplayName = "paid")]
    [InlineData(2027, "Waived", 1, 25, TestDisplayName = "waived")]
    public void Validate_ShouldSucceed_WhenInRange(int year, string? status, int page, int pageSize)
    {
        // Arrange
        var request = ListFinesRequestFactory.Create(year, status, page, pageSize);

        // Act
        var result = new ListFinesRequestValidator().Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a value out of range")]
    [InlineData(1999, null, 1, 25, "ListFinesRequest.YearInvalid", TestDisplayName = "year too low")]
    [InlineData(2101, null, 1, 25, "ListFinesRequest.YearInvalid", TestDisplayName = "year too high")]
    [InlineData(2027, "Owed", 1, 25, "ListFinesRequest.StatusInvalid", TestDisplayName = "unknown status")]
    [InlineData(2027, null, 0, 25, "ListFinesRequest.PageInvalid", TestDisplayName = "page zero")]
    [InlineData(2027, null, 1, 0, "ListFinesRequest.PageSizeInvalid", TestDisplayName = "no rows")]
    [InlineData(2027, null, 1, 101, "ListFinesRequest.PageSizeInvalid", TestDisplayName = "too many rows")]
    public void Validate_ShouldFail_WhenOutOfRange(int year, string? status, int page, int pageSize, string errorCode)
    {
        // Arrange
        var request = ListFinesRequestFactory.Create(year, status, page, pageSize);

        // Act
        var result = new ListFinesRequestValidator().Validate(request);

        // Assert
        result.Errors.ShouldContain(error => error.ErrorCode == errorCode);
    }
}
