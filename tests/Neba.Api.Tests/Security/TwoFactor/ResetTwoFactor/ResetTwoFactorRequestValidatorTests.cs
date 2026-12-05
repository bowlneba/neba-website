using Neba.Api.Security.TwoFactor.ResetTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.ResetTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class ResetTwoFactorRequestValidatorTests
{
    private readonly ResetTwoFactorRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a ULID")]
    public void Validate_ShouldSucceed_ForAUlid()
    {
        // Arrange
        var request = ResetTwoFactorRequestFactory.Create();

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact(DisplayName = "Validate should refuse an ID that is not a ULID")]
    public void Validate_ShouldFail_ForAMalformedId()
    {
        // Arrange
        var request = ResetTwoFactorRequestFactory.Create(userId: "not-a-ulid");

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == "ResetTwoFactorRequest.UserIdInvalid");
    }
}