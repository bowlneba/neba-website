using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.StartTwoFactorSetup;

[UnitTest]
[Component("Security")]
public sealed class StartTwoFactorSetupRequestValidatorTests
{
    private readonly StartTwoFactorSetupRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a complete request")]
    public void Validate_ShouldSucceed_ForACompleteRequest()
    {
        // Arrange
        var request = StartTwoFactorSetupRequestFactory.Create();

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should refuse a missing or over-long password")]
    [InlineData(0, "StartTwoFactorSetupRequest.PasswordRequired", TestDisplayName = "Missing")]
    [InlineData(1025, "StartTwoFactorSetupRequest.PasswordTooLong", TestDisplayName = "Over-long")]
    public void Validate_ShouldFail_ForAWrongLength(int length, string errorCode)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(errorCode);
        var request = StartTwoFactorSetupRequestFactory.Create(password: new string('1', length));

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
        var request = StartTwoFactorSetupRequestFactory.Create() with { Setup = null };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("StartTwoFactorSetupRequest.SetupRequired");
    }
#nullable enable
}
