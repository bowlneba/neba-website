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

    private static readonly DateTimeOffset CodeTime = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    [Fact(DisplayName = "ContinueCodeTime keeps the time when the caller had two-factor and two-factor sign-in is on")]
    public void ContinueCodeTime_ShouldKeepTime_WhenCallerHadTwoFactorAndItIsOn()
    {
        // Arrange
        var callerMethods = AuthenticationMethods.TwoFactor;

        // Act
        var result = SessionAuthenticationMethods.ContinueCodeTime(callerMethods, CodeTime, twoFactorEnabled: true);

        // Assert
        result.ShouldBe(CodeTime);
    }

    [Fact(DisplayName = "ContinueCodeTime drops the time when two-factor sign-in is off")]
    public void ContinueCodeTime_ShouldDropTime_WhenTwoFactorIsOff()
    {
        // Arrange
        var callerMethods = AuthenticationMethods.TwoFactor;

        // Act
        var result = SessionAuthenticationMethods.ContinueCodeTime(callerMethods, CodeTime, twoFactorEnabled: false);

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "ContinueCodeTime drops the time when the caller did not sign in with two factors")]
    public void ContinueCodeTime_ShouldDropTime_WhenCallerWasPasswordOnly()
    {
        // Arrange
        var callerMethods = AuthenticationMethods.PasswordOnly;

        // Act
        var result = SessionAuthenticationMethods.ContinueCodeTime(callerMethods, CodeTime, twoFactorEnabled: true);

        // Assert
        result.ShouldBeNull();
    }

    [Fact(DisplayName = "ContinueCodeTime never creates a time the caller did not have")]
    public void ContinueCodeTime_ShouldNeverCreateTime_WhenCallerHadNone()
    {
        // Arrange
        var callerMethods = AuthenticationMethods.TwoFactor;

        // Act
        var result = SessionAuthenticationMethods.ContinueCodeTime(callerMethods, null, twoFactorEnabled: true);

        // Assert
        result.ShouldBeNull();
    }
}
