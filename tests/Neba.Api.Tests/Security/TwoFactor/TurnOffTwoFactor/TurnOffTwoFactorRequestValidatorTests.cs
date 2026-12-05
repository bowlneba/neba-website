using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.TurnOffTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class TurnOffTwoFactorRequestValidatorTests
{
    private readonly TurnOffTwoFactorRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a complete request")]
    public void Validate_ShouldSucceed_ForACompleteRequest()
    {
        // Arrange
        var request = TurnOffTwoFactorRequestFactory.Create();

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a missing or over-long password or code")]
    [InlineData(0, 6, "TurnOffTwoFactorRequest.PasswordRequired", TestDisplayName = "No password")]
    [InlineData(1025, 6, "TurnOffTwoFactorRequest.PasswordTooLong", TestDisplayName = "Long password")]
    [InlineData(12, 0, "TurnOffTwoFactorRequest.CodeRequired", TestDisplayName = "No code")]
    [InlineData(12, 33, "TurnOffTwoFactorRequest.CodeTooLong", TestDisplayName = "Long code")]
    public void Validate_ShouldFail_ForAWrongLength(int passwordLength, int codeLength, string errorCode)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(errorCode);
        var request = TurnOffTwoFactorRequestFactory.Create(
            password: new string('a', passwordLength), code: new string('1', codeLength));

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
        var request = TurnOffTwoFactorRequestFactory.Create() with { Proof = null };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("TurnOffTwoFactorRequest.ProofRequired");
    }
#nullable enable
}
