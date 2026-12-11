using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Contracts.Security;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Password;
using Neba.Api.Security.Password.ChangePassword;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.Password.ChangePassword;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class ChangePasswordCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string NewPassword = "NewPassword1!";

    private static readonly JwtSettings TestJwtSettings = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = "test-signing-key-must-be-at-least-32-bytes-long!",
        AccessTokenExpiryMinutes = 15,
        RefreshTokenExpiryDays = 7
    };

    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();

        _emailSender
            .Setup(sender => sender.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private ChangePasswordCommandHandler CreateHandler(IServiceScope scope, IEmailSender? emailSender = null)
        => new(
            scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>(),
            scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>(),
            fixture.CreateDbContext(),
            new JwtTokenService(TestJwtSettings, TimeProvider.System),
            TimeProvider.System,
            new PasswordChangedNotifier(
                emailSender ?? _emailSender.Object,
                new WebsiteSettings { BaseUrl = "https://bowlneba.com" },
                NullLogger<PasswordChangedNotifier>.Instance));

    private static async Task<ApplicationUser> SeedUserAsync(UserManager<ApplicationUser> userManager)
    {
        var user = ApplicationUserFactory.Create(userName: LoginRequestFactory.ValidEmail, email: LoginRequestFactory.ValidEmail);
        user.EmailConfirmed = true;
        await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword);
        return user;
    }

    private static ChangePasswordCommand CreateCommand(Ulid userId, string currentPassword = LoginRequestFactory.ValidPassword)
        => new()
        {
            UserId = userId,
            CurrentPassword = currentPassword,
            NewPassword = NewPassword,
            CallerAuthenticationMethods = AuthenticationMethods.PasswordOnly
        };

    [Fact(DisplayName = "HandleAsync returns UserNotFound when no user matches the ID")]
    public async Task HandleAsync_ShouldReturnUserNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();

        // Act
        var result = await CreateHandler(scope).HandleAsync(CreateCommand(Ulid.NewUlid()), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync changes the password, returns tokens, and emails a notice when the current password is correct")]
    public async Task HandleAsync_ShouldChangePasswordAndReturnTokens_WhenCurrentPasswordIsCorrect()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);

        // Act
        var result = await CreateHandler(scope).HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.AccessToken.ShouldNotBeNullOrWhiteSpace();
        result.Value.RefreshToken.ShouldNotBeNullOrWhiteSpace();
        result.Value.UserId.ShouldBe(user.Id);
        result.Value.Email.ShouldBe(LoginRequestFactory.ValidEmail);

        var freshUser = await userManager.FindByIdAsync(user.Id.ToString());
        (await userManager.CheckPasswordAsync(freshUser!, NewPassword)).ShouldBeTrue();
        (await userManager.CheckPasswordAsync(freshUser!, LoginRequestFactory.ValidPassword)).ShouldBeFalse();

        _emailSender.Verify(
            sender => sender.SendAsync(
                It.Is<EmailMessage>(m => m.To == LoginRequestFactory.ValidEmail && m.Subject == "Your BowlNEBA password was changed"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "HandleAsync replaces the stored refresh token with the one it returns")]
    public async Task HandleAsync_ShouldReplaceStoredRefreshToken_WhenChangeSucceeds()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);
        await RefreshTokenStore.StoreAsync(userManager, user, "old-refresh-token", AuthenticationMethods.PasswordOnly, null, TimeProvider.System);

        // Act
        var result = await CreateHandler(scope).HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        var stored = await RefreshTokenStore.GetStoredJsonAsync(userManager, (await userManager.FindByIdAsync(user.Id.ToString()))!);
        stored.ShouldNotBeNull();
        stored.ShouldContain(RefreshTokenStore.ComputeHash(result.Value.RefreshToken));
        stored.ShouldNotContain(RefreshTokenStore.ComputeHash("old-refresh-token"));
    }

    [Fact(DisplayName = "HandleAsync returns IncorrectCurrentPassword and changes nothing when the current password is wrong")]
    public async Task HandleAsync_ShouldReturnIncorrectCurrentPassword_WhenCurrentPasswordIsWrong()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);
        await RefreshTokenStore.StoreAsync(userManager, user, "old-refresh-token", AuthenticationMethods.PasswordOnly, null, TimeProvider.System);

        // Act
        var result = await CreateHandler(scope).HandleAsync(CreateCommand(user.Id, "WrongPassword1"), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Validation);
        result.FirstError.Code.ShouldBe("ChangePassword.IncorrectCurrentPassword");

        var freshUser = await userManager.FindByIdAsync(user.Id.ToString());
        (await userManager.CheckPasswordAsync(freshUser!, LoginRequestFactory.ValidPassword)).ShouldBeTrue();
        (await RefreshTokenStore.GetStoredJsonAsync(userManager, freshUser!))!.ShouldContain(RefreshTokenStore.ComputeHash("old-refresh-token"));
        _emailSender.Verify(sender => sender.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "HandleAsync locks the account after repeated wrong current passwords, even for the correct one")]
    public async Task HandleAsync_ShouldReturnLockedOut_AfterRepeatedWrongCurrentPasswords()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);
        var handler = CreateHandler(scope);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await handler.HandleAsync(CreateCommand(user.Id, "WrongPassword1"), ct);
        }

        // Act
        var result = await handler.HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Conflict);
        result.FirstError.Code.ShouldBe("ChangePassword.LockedOut");
        var freshUser = await userManager.FindByIdAsync(user.Id.ToString());
        (await userManager.CheckPasswordAsync(freshUser!, LoginRequestFactory.ValidPassword)).ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync returns PasswordUnchanged when the new password equals the current one")]
    public async Task HandleAsync_ShouldReturnPasswordUnchanged_WhenPasswordsMatch()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);
        var command = new ChangePasswordCommand
        {
            CallerAuthenticationMethods = AuthenticationMethods.PasswordOnly,
            UserId = user.Id,
            CurrentPassword = LoginRequestFactory.ValidPassword,
            NewPassword = LoginRequestFactory.ValidPassword
        };

        // Act
        var result = await CreateHandler(scope).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("ChangePassword.PasswordUnchanged");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Validation);
    }

    [Fact(DisplayName = "HandleAsync returns validation errors when the new password breaks the password policy")]
    public async Task HandleAsync_ShouldReturnValidationErrors_WhenNewPasswordIsWeak()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);
        var command = new ChangePasswordCommand
        {
            CallerAuthenticationMethods = AuthenticationMethods.PasswordOnly,
            UserId = user.Id,
            CurrentPassword = LoginRequestFactory.ValidPassword,
            NewPassword = "weak"
        };

        // Act
        var result = await CreateHandler(scope).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.Errors.ShouldAllBe(error => error.Type == ErrorOr.ErrorType.Validation);
        result.Errors.ShouldAllBe(error => error.Code.StartsWith("ChangePassword.", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "HandleAsync still succeeds when the notice email fails to send")]
    public async Task HandleAsync_ShouldStillSucceed_WhenNoticeEmailFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await SeedUserAsync(userManager);
        var failingSender = new Mock<IEmailSender>(MockBehavior.Strict);
        failingSender
            .Setup(sender => sender.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        // Act
        var result = await CreateHandler(scope, failingSender.Object).HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var freshUser = await userManager.FindByIdAsync(user.Id.ToString());
        (await userManager.CheckPasswordAsync(freshUser!, NewPassword)).ShouldBeTrue();
    }

    [Theory(DisplayName = "HandleAsync keeps two-factor only when the caller had it and two-factor sign-in is on")]
    [InlineData(true, true, true, TestDisplayName = "Had it, still on: kept")]
    [InlineData(true, false, false, TestDisplayName = "Had it, now off: dropped")]
    [InlineData(false, true, false, TestDisplayName = "Never had it: not added")]
    public async Task HandleAsync_ShouldCarryTheCallersMethods(bool callerHadTwoFactor, bool twoFactorEnabled, bool expected)
        => await AssertCarriesMethodsAndCodeTimeAsync(callerHadTwoFactor, twoFactorEnabled, expected, callerHadCodeTime: true);

    [Fact(DisplayName = "HandleAsync never creates a time of the last code for a two-factor session that had none")]
    public async Task HandleAsync_ShouldNotCreateACodeTime_WhenTheCallerHadNone()
        => await AssertCarriesMethodsAndCodeTimeAsync(callerHadTwoFactor: true, twoFactorEnabled: true, expected: true, callerHadCodeTime: false);

    private async Task AssertCarriesMethodsAndCodeTimeAsync(
        bool callerHadTwoFactor, bool twoFactorEnabled, bool expected, bool callerHadCodeTime)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = ApplicationUserFactory.Create(
            userName: LoginRequestFactory.ValidEmail,
            email: LoginRequestFactory.ValidEmail,
            emailConfirmed: true,
            twoFactorEnabled: twoFactorEnabled);
        await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword);
        // For a two-factor user the password check reads the request, to look for a remembered device.
        scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>().Context =
            new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var callerCodeTime = new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
        var command = new ChangePasswordCommand
        {
            UserId = user.Id,
            CurrentPassword = LoginRequestFactory.ValidPassword,
            NewPassword = NewPassword,
            CallerAuthenticationMethods = callerHadTwoFactor
                ? AuthenticationMethods.TwoFactor
                : AuthenticationMethods.PasswordOnly,
            CallerCodeAcceptedAt = callerHadCodeTime ? callerCodeTime : null
        };

        // Act
        var result = await CreateHandler(scope).HandleAsync(command, ct);

        // Assert
        var expectedCodeTime = expected && callerHadCodeTime ? callerCodeTime : (DateTimeOffset?)null;
        var methods = expected ? AuthenticationMethods.TwoFactor : AuthenticationMethods.PasswordOnly;
        new JwtSecurityTokenHandler().ReadJwtToken(result.Value.AccessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value)
            .ShouldBe(methods);
        var stored = await RefreshTokenStore.GetStoredJsonAsync(userManager, (await userManager.FindByIdAsync(user.Id.ToString()))!);
        JsonSerializer.Deserialize<StoredRefreshToken>(stored!).ShouldNotBeNull().AuthenticationMethods.ShouldBe(methods);
        JsonSerializer.Deserialize<StoredRefreshToken>(stored!).ShouldNotBeNull().TwoFactorCodeAcceptedAt.ShouldBe(expectedCodeTime);
        var codeClaim = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.AccessToken).Claims
            .SingleOrDefault(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType)?.Value;
        codeClaim.ShouldBe(expectedCodeTime?.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory(DisplayName = "HandleAsync clears the failed sign-in count only for a user without two-factor sign-in")]
    [InlineData(true, 2, TestDisplayName = "Two-factor on: kept, so a new password buys no more guesses")]
    [InlineData(false, 0, TestDisplayName = "Two-factor off: cleared")]
    public async Task HandleAsync_ShouldKeepTheFailedCount_WhenTwoFactorIsOn(bool twoFactorEnabled, int expectedCount)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = ApplicationUserFactory.Create(
            userName: LoginRequestFactory.ValidEmail,
            email: LoginRequestFactory.ValidEmail,
            emailConfirmed: true,
            twoFactorEnabled: twoFactorEnabled);
        await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword);
        // For a two-factor user the password check reads the request, to look for a remembered device.
        scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>().Context =
            new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var handler = CreateHandler(scope);
        await handler.HandleAsync(CreateCommand(user.Id, "WrongPassword1"), ct);
        await handler.HandleAsync(CreateCommand(user.Id, "WrongPassword1"), ct);

        // Act
        var result = await handler.HandleAsync(CreateCommand(user.Id), ct);

        // Assert
        result.IsError.ShouldBeFalse();
        using var readScope = fixture.CreateScope();
        var stored = await readScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
            .FindByIdAsync(user.Id.ToString());
        stored!.AccessFailedCount.ShouldBe(expectedCount);
    }
}