using FluentValidation.TestHelper;

using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.BowlingCenters;

namespace Neba.Api.Tests.Features.BowlingCenters.GetBowlingCenterRecord;

[UnitTest]
[Component("BowlingCenters")]
public sealed class GetBowlingCenterRecordRequestValidatorTests
{
    private readonly GetBowlingCenterRecordRequestValidator _validator = new();

    [Theory(DisplayName = "A certification number or a placeholder should pass")]
    [InlineData("12345", TestDisplayName = "Digits")]
    [InlineData("x001", TestDisplayName = "Placeholder")]
    [InlineData("123456", TestDisplayName = "Longest")]
    public async Task Validate_ShouldPass(string certificationNumber)
    {
        // Arrange
        var request = GetBowlingCenterRecordRequestFactory.Create(certificationNumber: certificationNumber);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory(DisplayName = "An empty or long certification number should fail")]
    [InlineData("", "GetBowlingCenterRecordRequest.CertificationNumberRequired", TestDisplayName = "Empty")]
    [InlineData("1234567", "GetBowlingCenterRecordRequest.CertificationNumberTooLong", TestDisplayName = "Too long")]
    public async Task Validate_ShouldFail(string certificationNumber, string errorCode)
    {
        // Arrange
        var request = GetBowlingCenterRecordRequestFactory.Create(certificationNumber: certificationNumber);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe(errorCode);
    }
}
