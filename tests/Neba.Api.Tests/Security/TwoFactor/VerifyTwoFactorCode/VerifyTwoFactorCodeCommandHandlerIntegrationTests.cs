using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;

using ErrorOr;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;
using Neba.Api.Tests.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.VerifyTwoFactorCode;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class VerifyTwoFactorCodeCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const int AttemptsBeforeLockout = 5;

    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly FakeLogger<VerifyTwoFactorCodeCommandHandler> _logger = new();
    private readonly List<string> _subjects = [];

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => _subjects.Add(message.Subject))
            .Returns(Task.CompletedTask);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private async Task<(ApplicationUser User, TwoFactorEnrollment Enrollment)> SeedAsync()
    {
        using var scope = fixture.CreateScope();
        return await TwoFactorUserSeeder.SeedAsync(Users(scope));
    }

    private async Task<ErrorOr<VerifyTwoFactorCodeDto>> VerifyAsync(Ulid userId, string code, bool isRecoveryCode = false)
    {
        using var scope = fixture.CreateScope();
        var users = Users(scope);
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var handler = new VerifyTwoFactorCodeCommandHandler(
            users,
            new LockedUserTransaction(dbContext),
            new SecondFactorVerifier(users, signInManager),
            new SessionStarter(users, dbContext, new JwtTokenService(TestAccessTokenFactory.Settings, TimeProvider.System), TimeProvider.System),
            new TwoFactorNotifier(
                _emailSender.Object,
                new WebsiteSettings { BaseUrl = "https://bowlneba.com" },
                new FakeLogger<TwoFactorNotifier>()),
            _logger);

        return await handler.HandleAsync(
            new VerifyTwoFactorCodeCommand { UserId = userId, Code = code, IsRecoveryCode = isRecoveryCode },
            TestContext.Current.CancellationToken);
    }

    private async Task<ApplicationUser> ReloadAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        return (await Users(scope).FindByIdAsync(userId.ToString()))!;
    }

    private async Task<StoredRefreshToken> StoredAsync(ApplicationUser user)
    {
        using var scope = fixture.CreateScope();
        var json = await RefreshTokenStore.GetStoredJsonAsync(Users(scope), user);
        return JsonSerializer.Deserialize<StoredRefreshToken>(json!)!;
    }

    [Theory(DisplayName = "HandleAsync starts a two-factor session whose code time is now, for a correct code")]
    [InlineData(false, TestDisplayName = "App code")]
    [InlineData(true, TestDisplayName = "Recovery code")]
    public async Task HandleAsync_ShouldStartASessionWithTheCodeTime_ForACorrectCode(bool isRecoveryCode)
    {
        // Arrange
        var before = DateTimeOffset.UtcNow.AddSeconds(-2);
        var (user, enrollment) = await SeedAsync();
        var code = isRecoveryCode ? enrollment.RecoveryCodes[0] : AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var result = await VerifyAsync(user.Id, code, isRecoveryCode);

        // Assert
        result.IsError.ShouldBeFalse();
        var after = DateTimeOffset.UtcNow.AddSeconds(2);
        result.Value.UserId.ShouldBe(user.Id);
        result.Value.Email.ShouldBe(user.Email);
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.AccessToken).Claims.ToList();
        claims.Where(c => c.Type == AuthenticationMethods.ClaimType).Select(c => c.Value).ShouldBe(AuthenticationMethods.TwoFactor);
        var claimTime = DateTimeOffset.FromUnixTimeSeconds(long.Parse(
            claims.Single(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType).Value, CultureInfo.InvariantCulture));
        claimTime.ShouldBeInRange(before, after);
        var stored = await StoredAsync(await ReloadAsync(user.Id));
        stored.TwoFactorCodeAcceptedAt.ShouldNotBeNull().ShouldBeInRange(before, after);
        stored.AuthenticationMethods.ShouldBe(AuthenticationMethods.TwoFactor);
    }

    [Fact(DisplayName = "HandleAsync emails the recovery code notice once for a recovery code, and none for an app code")]
    public async Task HandleAsync_ShouldEmailOnlyForARecoveryCode()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        await VerifyAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));
        var afterApp = _subjects.Count;
        await VerifyAsync(user.Id, enrollment.RecoveryCodes[0], isRecoveryCode: true);

        // Assert
        afterApp.ShouldBe(0);
        _subjects.ShouldBe(["A BowlNEBA recovery code was used"]);
    }

    [Fact(DisplayName = "HandleAsync returns IncorrectCode for a wrong code and counts it toward lockout")]
    public async Task HandleAsync_ShouldCountAWrongCode()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await VerifyAsync(user.Id, AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey));

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
        (await ReloadAsync(user.Id)).AccessFailedCount.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync returns LockedOut once wrong codes reach the limit")]
    public async Task HandleAsync_ShouldLockOut_AfterRepeatedWrongCodes()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var wrong = AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey);

        // Act
        for (var attempt = 0; attempt < AttemptsBeforeLockout; attempt++)
        {
            await VerifyAsync(user.Id, wrong);
        }

        var result = await VerifyAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.LockedOut.Code);
    }

    [Fact(DisplayName = "HandleAsync returns NotOn for a user without two-factor sign-in")]
    public async Task HandleAsync_ShouldReturnNotOn_WhenTwoFactorIsOff()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();

        // Act
        var result = await VerifyAsync(user.Id, "123456");

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.NotOn.Code);
    }

    [Fact(DisplayName = "HandleAsync returns UserNotFound when no user matches")]
    public async Task HandleAsync_ShouldReturnUserNotFound_WhenTheUserIsMissing()
    {
        // Arrange
        var userId = Ulid.NewUlid();

        // Act
        var result = await VerifyAsync(userId, "123456");

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.UserNotFound.Code);
    }

    [Fact(DisplayName = "HandleAsync keeps the security stamp and resets the failed count on success")]
    public async Task HandleAsync_ShouldKeepTheStampAndResetTheCount_OnSuccess()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        using (var scope = fixture.CreateScope())
        {
            var stored = (await Users(scope).FindByIdAsync(user.Id.ToString()))!;
            (await Users(scope).AccessFailedAsync(stored)).Succeeded.ShouldBeTrue();
        }

        var stampBefore = (await ReloadAsync(user.Id)).SecurityStamp;

        // Act
        var result = await VerifyAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        result.IsError.ShouldBeFalse();
        var after = await ReloadAsync(user.Id);
        after.SecurityStamp.ShouldBe(stampBefore);
        after.AccessFailedCount.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync logs the user and the outcome and never the code")]
    public async Task HandleAsync_ShouldLogTheUserOnly()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var code = enrollment.RecoveryCodes[0];

        // Act
        await VerifyAsync(user.Id, code, isRecoveryCode: true);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldContain(user.Id.ToString());
        record.Message.ShouldNotContain(code);
        record.Message.ShouldNotContain(user.Email!);
    }

    [Fact(DisplayName = "HandleAsync counts the code check with its outcome")]
    public async Task HandleAsync_ShouldCountTheCheck()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await VerifyAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));
        await VerifyAsync(user.Id, "000000");

        // Assert
        measurements.Changes.ShouldContain(("code_verified", "success"));
        measurements.Changes.ShouldContain(("code_verified", "wrong_code"));
    }

    [Fact(DisplayName = "HandleAsync lets a code work once, so a second use of the same app code fails")]
    public async Task HandleAsync_ShouldAcceptAnAppCodeOnce()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var code = AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var results = await Task.WhenAll(VerifyAsync(user.Id, code), VerifyAsync(user.Id, code));

        // Assert
        results.Count(r => !r.IsError).ShouldBe(1);
        results.Single(r => r.IsError).FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
    }
}
