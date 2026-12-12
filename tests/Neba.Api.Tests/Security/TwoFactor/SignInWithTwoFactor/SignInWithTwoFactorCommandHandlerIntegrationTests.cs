using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;

using ErrorOr;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.SignInWithTwoFactor;
using Neba.Api.Tests.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.SignInWithTwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class SignInWithTwoFactorCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const int AttemptsBeforeLockout = 5;

    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly FakeLogger<SignInWithTwoFactorCommandHandler> _logger = new();
    private int _emailCount;

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private SignInWithTwoFactorCommandHandler CreateHandler(
        IServiceScope scope, UserManager<ApplicationUser>? userManager = null)
    {
        var users = userManager ?? Users(scope);
        var signInManager = ActivatorUtilities.CreateInstance<SignInManager<ApplicationUser>>(scope.ServiceProvider, users);
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var jwtTokenService = new JwtTokenService(TestAccessTokenFactory.Settings, TimeProvider.System);

        return new SignInWithTwoFactorCommandHandler(
            users,
            signInManager,
            new LockedUserTransaction(dbContext),
            new SecondFactorVerifier(users, signInManager),
            new SessionStarter(users, dbContext, jwtTokenService, TimeProvider.System),
            new TwoFactorNotifier(
                _emailSender.Object,
                new WebsiteSettings { BaseUrl = "https://bowlneba.com" },
                NullLogger<TwoFactorNotifier>.Instance),
            _logger);
    }

    private async Task<(ApplicationUser User, TwoFactorEnrollment Enrollment)> SeedAsync(ApplicationUser? user = null)
    {
        using var scope = fixture.CreateScope();
        return await TwoFactorUserSeeder.SeedAsync(Users(scope), user);
    }

    private async Task<string> ChallengeAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = (await userManager.FindByIdAsync(userId.ToString()))!;

        return await userManager.GenerateUserTokenAsync(
            user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose);
    }

    private async Task<ApplicationUser> ReloadAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        return (await Users(scope).FindByIdAsync(userId.ToString()))!;
    }

    private async Task LockAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = (await userManager.FindByIdAsync(userId.ToString()))!;
        (await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5))).Succeeded.ShouldBeTrue();
    }

    private static SignInWithTwoFactorCommand Command(Ulid userId, string challenge, string code, bool isRecoveryCode = false)
        => new() { UserId = userId, Challenge = challenge, Code = code, IsRecoveryCode = isRecoveryCode };

    private async Task<ErrorOr<SignInWithTwoFactorDto>> SignInAsync(SignInWithTwoFactorCommand command)
    {
        using var scope = fixture.CreateScope();
        return await CreateHandler(scope).HandleAsync(command, TestContext.Current.CancellationToken);
    }

    private void ExpectEmail()
        => _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((_, _) => _emailCount++)
            .Returns(Task.CompletedTask);

    [Theory(DisplayName = "HandleAsync starts a two-factor session for a correct code")]
    [InlineData(false, TestDisplayName = "App code")]
    [InlineData(true, TestDisplayName = "Recovery code")]
    public async Task HandleAsync_ShouldStartATwoFactorSession_ForACorrectCode(bool isRecoveryCode)
    {
        // Arrange
        ExpectEmail();
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var code = isRecoveryCode ? enrollment.RecoveryCodes[0] : AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var result = await SignInAsync(Command(user.Id, challenge, code, isRecoveryCode));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.UserId.ShouldBe(user.Id);
        result.Value.Email.ShouldBe(user.Email);
        new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.AccessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value)
            .ShouldBe(AuthenticationMethods.TwoFactor);

        using var scope = fixture.CreateScope();
        var stored = await Users(scope).GetAuthenticationTokenAsync(await ReloadAsync(user.Id), "RefreshToken", "RefreshToken");
        JsonSerializer.Deserialize<StoredRefreshToken>(stored!)
            .ShouldNotBeNull().AuthenticationMethods.ShouldBe(AuthenticationMethods.TwoFactor);
        _emailCount.ShouldBe(isRecoveryCode ? 1 : 0);
    }

    [Fact(DisplayName = "HandleAsync records the time of the code in the session and the access token")]
    public async Task HandleAsync_ShouldRecordTheCodeTime_ForACorrectCode()
    {
        // Arrange
        var before = DateTimeOffset.UtcNow.AddSeconds(-2);
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var code = AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var result = await SignInAsync(Command(user.Id, challenge, code));

        // Assert
        result.IsError.ShouldBeFalse();
        var after = DateTimeOffset.UtcNow.AddSeconds(2);
        var claim = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.AccessToken).Claims
            .Single(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType).Value;
        var claimTime = DateTimeOffset.FromUnixTimeSeconds(long.Parse(claim, System.Globalization.CultureInfo.InvariantCulture));
        claimTime.ShouldBeInRange(before, after);

        using var scope = fixture.CreateScope();
        var stored = await Users(scope).GetAuthenticationTokenAsync(await ReloadAsync(user.Id), "RefreshToken", "RefreshToken");
        JsonSerializer.Deserialize<StoredRefreshToken>(stored!)
            .ShouldNotBeNull().TwoFactorCodeAcceptedAt.ShouldNotBeNull().ShouldBeInRange(before, after);
    }

    [Theory(DisplayName = "HandleAsync refuses a bad challenge without saying whether the account is locked")]
    [InlineData("Garbage", TestDisplayName = "Not a challenge")]
    [InlineData("OtherUser", TestDisplayName = "Another user's challenge")]
    [InlineData("Stale", TestDisplayName = "Security stamp renewed since")]
    [InlineData("TurnedOff", TestDisplayName = "Two-factor turned off since")]
    public async Task HandleAsync_ShouldReturnInvalidChallenge_EvenWhenLocked(string scenario)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(scenario);
        var (user, enrollment) = await SeedAsync();
        var (other, _) = await SeedAsync(ApplicationUserFactory.Create(
            userName: "other@bowlneba.com", email: "other@bowlneba.com", emailConfirmed: true));
        var challenge = scenario switch
        {
            "Garbage" => "not-a-challenge",
            "OtherUser" => await ChallengeAsync(other.Id),
            _ => await ChallengeAsync(user.Id)
        };

        using (var scope = fixture.CreateScope())
        {
            var userManager = Users(scope);
            var stored = (await userManager.FindByIdAsync(user.Id.ToString()))!;

            if (scenario == "Stale")
            {
                (await userManager.UpdateSecurityStampAsync(stored)).Succeeded.ShouldBeTrue();
            }
            else if (scenario == "TurnedOff")
            {
                (await userManager.SetTwoFactorEnabledAsync(stored, enabled: false)).Succeeded.ShouldBeTrue();
                challenge = await ChallengeAsync(user.Id);
            }
        }

        await LockAsync(user.Id);

        // Act
        var result = await SignInAsync(
            Command(user.Id, challenge, AuthenticatorCodeFactory.Create(enrollment.SharedKey)));

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe(TwoFactorErrors.InvalidChallenge.Code);
    }

    [Fact(DisplayName = "HandleAsync refuses a user that does not exist as a bad challenge")]
    public async Task HandleAsync_ShouldReturnInvalidChallenge_WhenUserDoesNotExist()
    {
        // Arrange
        var command = Command(Ulid.NewUlid(), "not-a-challenge", "123456");

        // Act
        var result = await SignInAsync(command);

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.InvalidChallenge.Code);
    }

    [Fact(DisplayName = "HandleAsync tells a user with a valid challenge that the account is locked")]
    public async Task HandleAsync_ShouldReturnLockedOut_WhenChallengeIsValidAndAccountLocked()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        await LockAsync(user.Id);

        // Act
        var result = await SignInAsync(
            Command(user.Id, challenge, AuthenticatorCodeFactory.Create(enrollment.SharedKey)));

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.LockedOut.Code);
    }

    [Fact(DisplayName = "HandleAsync counts each wrong code and locks the account on the fifth")]
    public async Task HandleAsync_ShouldCountWrongCodes_AndLockOnTheFifth()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var command = Command(user.Id, challenge, AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey));
        var first = await SignInAsync(command);
        var countAfterFirst = (await ReloadAsync(user.Id)).AccessFailedCount;

        for (var attempt = 2; attempt < AttemptsBeforeLockout; attempt++)
        {
            await SignInAsync(command);
        }

        // Act
        var fifth = await SignInAsync(command);

        // Assert
        first.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
        countAfterFirst.ShouldBe(1);
        fifth.FirstError.Code.ShouldBe(TwoFactorErrors.LockedOut.Code);
    }

    [Fact(DisplayName = "HandleAsync counts both of two wrong codes sent at once")]
    public async Task HandleAsync_ShouldCountBothWrongCodes_WhenSentAtOnce()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var command = Command(user.Id, challenge, AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey));

        // Act
        var results = await Task.WhenAll(SignInAsync(command), SignInAsync(command));

        // Assert
        results.ShouldAllBe(r => r.FirstError.Code == TwoFactorErrors.IncorrectCode.Code);
        (await ReloadAsync(user.Id)).AccessFailedCount.ShouldBe(2);
    }

    [Fact(DisplayName = "HandleAsync accepts a challenge only once")]
    public async Task HandleAsync_ShouldAcceptAChallengeOnce()
    {
        // Arrange
        ExpectEmail();
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var first = await SignInAsync(Command(user.Id, challenge, enrollment.RecoveryCodes[0], isRecoveryCode: true));

        // Act
        var second = await SignInAsync(Command(user.Id, challenge, enrollment.RecoveryCodes[1], isRecoveryCode: true));

        // Assert
        first.IsError.ShouldBeFalse();
        second.FirstError.Code.ShouldBe(TwoFactorErrors.InvalidChallenge.Code);
    }

    [Fact(DisplayName = "HandleAsync accepts a recovery code only once")]
    public async Task HandleAsync_ShouldAcceptARecoveryCodeOnce()
    {
        // Arrange
        ExpectEmail();
        var (user, enrollment) = await SeedAsync();
        var code = enrollment.RecoveryCodes[0];
        var first = await SignInAsync(Command(user.Id, await ChallengeAsync(user.Id), code, isRecoveryCode: true));

        // Act
        var second = await SignInAsync(Command(user.Id, await ChallengeAsync(user.Id), code, isRecoveryCode: true));

        // Assert
        first.IsError.ShouldBeFalse();
        second.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
    }

    [Fact(DisplayName = "HandleAsync counts nothing when the key vault is unreachable, and a recovery code still works")]
    public async Task HandleAsync_ShouldStillTakeARecoveryCode_WhenKeyVaultIsUnreachable()
    {
        // Arrange
        ExpectEmail();
        var ct = TestContext.Current.CancellationToken;
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var appCode = Command(user.Id, challenge, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        using var appScope = fixture.CreateScope();
        using var appUsers = UserManagerWithoutKeyVaultFactory.Create(appScope.ServiceProvider);
        var failure = await Should.ThrowAsync<InvalidOperationException>(
            () => CreateHandler(appScope, appUsers).HandleAsync(appCode, ct));
        var countAfterFailure = (await ReloadAsync(user.Id)).AccessFailedCount;

        using var scope = fixture.CreateScope();
        using var userManager = UserManagerWithoutKeyVaultFactory.Create(scope.ServiceProvider);

        // Act
        var result = await CreateHandler(scope, userManager)
            .HandleAsync(Command(user.Id, challenge, enrollment.RecoveryCodes[0], isRecoveryCode: true), ct);

        // Assert
        failure.ShouldNotBeNull();
        countAfterFailure.ShouldBe(0);
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync signs in even when the recovery code notice cannot be sent")]
    public async Task HandleAsync_ShouldSignIn_WhenTheNoticeFails()
    {
        // Arrange
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("smtp down"));
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);

        // Act
        var result = await SignInAsync(Command(user.Id, challenge, enrollment.RecoveryCodes[0], isRecoveryCode: true));

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync logs and counts a sign-in without logging the code or challenge")]
    public async Task HandleAsync_ShouldLogAndCountASignIn()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var challenge = await ChallengeAsync(user.Id);
        var code = AuthenticatorCodeFactory.Create(enrollment.SharedKey);
        using var measurements = new TwoFactorMeasurements();

        // Act
        await SignInAsync(Command(user.Id, challenge, code));

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldBe($"User {user.Id} signed in with two factors. Recovery code: False");
        record.Message.ShouldNotContain(challenge);
        measurements.SignIns.ShouldContain(("app", "success"));
    }

    [Fact(DisplayName = "HandleAsync logs and counts a refused sign-in with its reason")]
    public async Task HandleAsync_ShouldLogAndCountARefusal()
    {
        // Arrange
        var (user, _) = await SeedAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await SignInAsync(Command(user.Id, "not-a-challenge", "123456", isRecoveryCode: true));

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldBe(
            $"Two-factor sign-in refused for user {user.Id}: {TwoFactorErrors.InvalidChallenge.Code}. Recovery code: True");
        measurements.SignIns.ShouldContain(("recovery_code", "invalid_challenge"));
    }
}