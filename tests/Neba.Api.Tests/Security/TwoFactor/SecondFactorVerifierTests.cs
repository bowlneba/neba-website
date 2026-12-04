using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class SecondFactorVerifierTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const int AttemptsBeforeLockout = 5;

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private static SecondFactorVerifier CreateVerifier(IServiceScope scope)
    {
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        // For a two-factor user the password check reads the request, to look for a remembered device.
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        return new SecondFactorVerifier(Users(scope), signInManager);
    }

    [Fact(DisplayName = "VerifyPasswordAsync succeeds for the right password")]
    public async Task VerifyPassword_ShouldSucceed_WhenPasswordIsRight()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var (user, _) = await TwoFactorUserSeeder.SeedAsync(Users(scope));

        // Act
        var result = await CreateVerifier(scope).VerifyPasswordAsync(user, LoginRequestFactory.ValidPassword);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "VerifyPasswordAsync counts wrong passwords until the account locks")]
    public async Task VerifyPassword_ShouldCountFailures_AndLock()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var (user, _) = await TwoFactorUserSeeder.SeedAsync(Users(scope));
        var verifier = CreateVerifier(scope);
        var first = await verifier.VerifyPasswordAsync(user, "WrongPassword1");

        for (var attempt = 1; attempt < AttemptsBeforeLockout; attempt++)
        {
            await verifier.VerifyPasswordAsync(user, "WrongPassword1");
        }

        // Act
        var result = await verifier.VerifyPasswordAsync(user, LoginRequestFactory.ValidPassword);

        // Assert
        first.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectPassword.Code);
        result.FirstError.Code.ShouldBe(TwoFactorErrors.LockedOut.Code);
    }

    [Fact(DisplayName = "VerifyCodeAsync accepts an app code typed with a space")]
    public async Task VerifyCode_ShouldAcceptAnAppCode_TypedWithASpace()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(Users(scope));
        var code = AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var result = await CreateVerifier(scope).VerifyCodeAsync(user, $"{code[..3]} {code[3..]}", isRecoveryCode: false);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "VerifyCodeAsync accepts a recovery code typed with spaces")]
    public async Task VerifyCode_ShouldAcceptARecoveryCode_TypedWithSpaces()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(Users(scope));
        var code = $" {enrollment.RecoveryCodes[0].Replace('-', ' ')} ";

        // Act
        var result = await CreateVerifier(scope).VerifyCodeAsync(user, code, isRecoveryCode: true);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Theory(DisplayName = "VerifyCodeAsync counts a code of only hyphens and spaces as a wrong code")]
    [InlineData(false, TestDisplayName = "App code")]
    [InlineData(true, TestDisplayName = "Recovery code")]
    public async Task VerifyCode_ShouldCountAnEmptyCode(bool isRecoveryCode)
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var (user, _) = await TwoFactorUserSeeder.SeedAsync(Users(scope));

        // Act
        var result = await CreateVerifier(scope).VerifyCodeAsync(user, " - - ", isRecoveryCode);

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
        user.AccessFailedCount.ShouldBe(1);
    }

    [Fact(DisplayName = "VerifyCodeAsync reports lockout on the wrong code that causes it, and then refuses a right one")]
    public async Task VerifyCode_ShouldReportLockout()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(Users(scope));
        var verifier = CreateVerifier(scope);

        for (var attempt = 1; attempt < AttemptsBeforeLockout; attempt++)
        {
            (await verifier.VerifyCodeAsync(user, AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey), isRecoveryCode: false))
                .FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
        }

        // Act
        var locking = await verifier.VerifyCodeAsync(
            user, AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey), isRecoveryCode: false);
        var right = await verifier.VerifyCodeAsync(
            user, AuthenticatorCodeFactory.Create(enrollment.SharedKey), isRecoveryCode: false);

        // Assert
        locking.FirstError.Code.ShouldBe(TwoFactorErrors.LockedOut.Code);
        right.FirstError.Code.ShouldBe(TwoFactorErrors.LockedOut.Code);
    }
}