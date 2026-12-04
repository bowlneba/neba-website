using Neba.Api.Contracts.Security;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.Domain;

[UnitTest]
[Component("Security")]
public sealed class SessionAuthenticationMethodsTests
{
    [Fact(DisplayName = "Continue keeps two-factor when the caller had it and two-factor sign-in is on")]
    public void Continue_ShouldKeepTwoFactor_WhenCallerHadItAndItIsOn()
    {
        // Arrange
        var callerMethods = AuthenticationMethods.TwoFactor;

        // Act
        var result = SessionAuthenticationMethods.Continue(callerMethods, twoFactorEnabled: true);

        // Assert
        result.ShouldBe(AuthenticationMethods.TwoFactor);
    }

    [Fact(DisplayName = "Continue drops two-factor when two-factor sign-in is off")]
    public void Continue_ShouldDropTwoFactor_WhenItIsOff()
    {
        // Arrange
        var callerMethods = AuthenticationMethods.TwoFactor;

        // Act
        var result = SessionAuthenticationMethods.Continue(callerMethods, twoFactorEnabled: false);

        // Assert
        result.ShouldBe(AuthenticationMethods.PasswordOnly);
    }

    [Theory(DisplayName = "Continue never adds two-factor")]
    [InlineData(true, TestDisplayName = "Two-factor sign-in on")]
    [InlineData(false, TestDisplayName = "Two-factor sign-in off")]
    public void Continue_ShouldNeverAddTwoFactor_WhenCallerDidNotHaveIt(bool twoFactorEnabled)
    {
        // Arrange
        IReadOnlyCollection<string> callerMethods = [];

        // Act
        var result = SessionAuthenticationMethods.Continue(callerMethods, twoFactorEnabled);

        // Assert
        result.ShouldBe(AuthenticationMethods.PasswordOnly);
    }
}