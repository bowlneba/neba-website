using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.ConfirmTwoFactorSetup;

[UnitTest]
[Component("Security")]
public sealed class ConfirmTwoFactorSetupRequestValidatorTests
{
    private readonly ConfirmTwoFactorSetupRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a complete request")]
    public void Validate_ShouldSucceed_ForACompleteRequest()
    {
        // Arrange
        var request = ConfirmTwoFactorSetupRequestFactory.Create();

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a missing or over-long code")]
    [InlineData(0, "ConfirmTwoFactorSetupRequest.CodeRequired", TestDisplayName = "Missing")]
    [InlineData(33, "ConfirmTwoFactorSetupRequest.CodeTooLong", TestDisplayName = "Over-long")]
    public void Validate_ShouldFail_ForAWrongLength(int length, string errorCode)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(errorCode);
        var request = ConfirmTwoFactorSetupRequestFactory.Create(code: new string('1', length));

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == errorCode);
    }

#nullable disable
    [Fact(DisplayName = "Validate should refuse a request with no input")]
    public void Validate_ShouldFail_WhenTheInputIsMissing()
    {
        // Arrange
        var request = ConfirmTwoFactorSetupRequestFactory.Create() with { Confirmation = null };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("ConfirmTwoFactorSetupRequest.ConfirmationRequired");
    }
#nullable enable
}
