using ErrorOr;

using Neba.Api.Contracts.Security;
using Neba.TestFactory.Attributes;
using Neba.Website.Server.Services;

namespace Neba.Website.Tests.Services;

[UnitTest]
[Component("Website.Services")]
public sealed class RecentCodeErrorExtensionsTests
{
    [Fact(DisplayName = "IsRecentCodeRequired should be true for the forbidden error with the problem code")]
    public void IsRecentCodeRequired_ShouldBeTrue_ForTheCodedForbidden()
    {
        // Arrange
        var error = Error.Forbidden(AuthenticationMethods.RecentCodeRequiredProblemCode, "Needs a code.");

        // Act
        var result = error.IsRecentCodeRequired;

        // Assert
        result.ShouldBeTrue();
    }

    [Theory(DisplayName = "IsRecentCodeRequired should be false for any other error")]
    [InlineData(ErrorType.Forbidden, "Other.Forbidden", TestDisplayName = "Another forbidden")]
    [InlineData(ErrorType.Failure, AuthenticationMethods.RecentCodeRequiredProblemCode, TestDisplayName = "Right code, wrong type")]
    [InlineData(ErrorType.Conflict, "Api.Op.Conflict", TestDisplayName = "Conflict")]
    public void IsRecentCodeRequired_ShouldBeFalse_ForOtherErrors(ErrorType type, string code)
    {
        // Arrange
        var error = Error.Custom((int)type, code, "Description.");

        // Act
        var result = error.IsRecentCodeRequired;

        // Assert
        result.ShouldBeFalse();
    }

    [Fact(DisplayName = "IsTooManyRequests should be true for the failure ApiExecutor makes for a 429")]
    public void IsTooManyRequests_ShouldBeTrue_ForTheTooManyRequestsFailure()
    {
        // Arrange
        var error = Error.Failure("Security.VerifyTwoFactorCode.TooManyRequests", "Too many tries.");

        // Act
        var result = error.IsTooManyRequests;

        // Assert
        result.ShouldBeTrue();
    }

    [Theory(DisplayName = "IsTooManyRequests should be false for any other error")]
    [InlineData(ErrorType.Failure, "Security.VerifyTwoFactorCode.HttpError", TestDisplayName = "Generic failure")]
    [InlineData(ErrorType.Validation, "Security.VerifyTwoFactorCode.TooManyRequests", TestDisplayName = "Right code, wrong type")]
    public void IsTooManyRequests_ShouldBeFalse_ForOtherErrors(ErrorType type, string code)
    {
        // Arrange
        var error = Error.Custom((int)type, code, "Description.");

        // Act
        var result = error.IsTooManyRequests;

        // Assert
        result.ShouldBeFalse();
    }
}
