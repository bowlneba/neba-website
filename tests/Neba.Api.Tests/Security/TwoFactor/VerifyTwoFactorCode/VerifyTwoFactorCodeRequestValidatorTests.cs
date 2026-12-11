using Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.VerifyTwoFactorCode;

[UnitTest]
[Component("Security")]
public sealed class VerifyTwoFactorCodeRequestValidatorTests
{
    private readonly VerifyTwoFactorCodeRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a complete request")]
    public void Validate_ShouldSucceed_ForACompleteRequest()
    {
        // Arrange
        var request = VerifyTwoFactorCodeRequestFactory.Create();

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should name the code when it has the wrong shape")]
    [InlineData("", "VerifyTwoFactorCodeRequest.CodeRequired", TestDisplayName = "No code")]
    [InlineData("123456789012345678901234567890123", "VerifyTwoFactorCodeRequest.CodeTooLong", TestDisplayName = "Long code")]
    public void Validate_ShouldFail_ForAWrongShape(string code, string errorCode)
    {
        // Arrange
        var request = VerifyTwoFactorCodeRequestFactory.Create(code: code);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == errorCode);
    }

#nullable disable
    [Fact(DisplayName = "Validate should refuse a request with no verification")]
    public void Validate_ShouldFail_WhenTheVerificationIsMissing()
    {
        // Arrange
        var request = VerifyTwoFactorCodeRequestFactory.Create() with { Verification = null };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("VerifyTwoFactorCodeRequest.VerificationRequired");
    }
#nullable enable
}
