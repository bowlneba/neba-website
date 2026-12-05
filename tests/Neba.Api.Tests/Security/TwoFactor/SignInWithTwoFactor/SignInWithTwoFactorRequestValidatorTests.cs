using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.SignInWithTwoFactor;

[UnitTest]
[Component("Security")]
public sealed class SignInWithTwoFactorRequestValidatorTests
{
    private readonly SignInWithTwoFactorRequestValidator _validator = new();

    [Fact(DisplayName = "Validate should succeed for a complete request")]
    public void Validate_ShouldSucceed_ForACompleteRequest()
    {
        // Arrange
        var request = SignInWithTwoFactorRequestFactory.Create();

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory(DisplayName = "Validate should name the field that has the wrong shape")]
    [InlineData("not-a-ulid", null, null, "SignInWithTwoFactorRequest.UserIdInvalid", TestDisplayName = "Bad user ID")]
    [InlineData("!!!!!!!!!!!!!!!!!!!!!!!!!!", null, null, "SignInWithTwoFactorRequest.UserIdInvalid", TestDisplayName = "26 characters that are no ULID")]
    [InlineData(null, "", null, "SignInWithTwoFactorRequest.ChallengeRequired", TestDisplayName = "No challenge")]
    [InlineData(null, null, "", "SignInWithTwoFactorRequest.CodeRequired", TestDisplayName = "No code")]
    [InlineData(null, null, "123456789012345678901234567890123", "SignInWithTwoFactorRequest.CodeTooLong", TestDisplayName = "Long code")]
    public void Validate_ShouldFail_ForAWrongShape(string? userId, string? challenge, string? code, string errorCode)
    {
        // Arrange
        var request = SignInWithTwoFactorRequestFactory.Create(userId: userId, challenge: challenge, code: code);

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == errorCode);
    }

    [Fact(DisplayName = "Validate should refuse a challenge over 2048 characters")]
    public void Validate_ShouldFail_ForAnOverLongChallenge()
    {
        // Arrange
        var request = SignInWithTwoFactorRequestFactory.Create(challenge: new string('a', 2049));

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldContain(e => e.ErrorCode == "SignInWithTwoFactorRequest.ChallengeTooLong");
    }

#nullable disable
    [Fact(DisplayName = "Validate should refuse a request with no input")]
    public void Validate_ShouldFail_WhenTheInputIsMissing()
    {
        // Arrange
        var request = SignInWithTwoFactorRequestFactory.Create() with { SignIn = null };

        // Act
        var result = _validator.Validate(request);

        // Assert
        result.Errors.ShouldHaveSingleItem().ErrorCode.ShouldBe("SignInWithTwoFactorRequest.SignInRequired");
    }
#nullable enable
}
