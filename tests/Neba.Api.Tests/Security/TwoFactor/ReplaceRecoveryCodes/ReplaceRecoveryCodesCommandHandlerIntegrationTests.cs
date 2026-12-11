using System.IdentityModel.Tokens.Jwt;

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
using Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;
using Neba.Api.Tests.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.ReplaceRecoveryCodes;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class ReplaceRecoveryCodesCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly FakeLogger<ReplaceRecoveryCodesCommandHandler> _logger = new();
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

    private async Task<ErrorOr<ReplaceRecoveryCodesDto>> ReplaceAsync(
        Ulid userId,
        string code,
        bool isRecoveryCode = false,
        string password = LoginRequestFactory.ValidPassword,
        IReadOnlyCollection<string>? callerMethods = null,
        DateTimeOffset? callerCodeAcceptedAt = null)
    {
        using var scope = fixture.CreateScope();
        var users = Users(scope);
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        // For a two-factor user the password check reads the request, to look for a remembered device.
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var handler = new ReplaceRecoveryCodesCommandHandler(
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
            new ReplaceRecoveryCodesCommand
            {
                UserId = userId,
                Password = password,
                Code = code,
                IsRecoveryCode = isRecoveryCode,
                CallerAuthenticationMethods = callerMethods ?? AuthenticationMethods.PasswordOnly,
                CallerCodeAcceptedAt = callerCodeAcceptedAt
            },
            TestContext.Current.CancellationToken);
    }

    private async Task<ApplicationUser> ReloadAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        return (await Users(scope).FindByIdAsync(userId.ToString()))!;
    }

    private async Task FailOnceAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        var user = (await Users(scope).FindByIdAsync(userId.ToString()))!;
        (await Users(scope).AccessFailedAsync(user)).Succeeded.ShouldBeTrue();
    }

    private async Task<bool> RedeemsAsync(Ulid userId, string recoveryCode)
    {
        using var scope = fixture.CreateScope();
        var user = (await Users(scope).FindByIdAsync(userId.ToString()))!;
        return (await Users(scope).RedeemTwoFactorRecoveryCodeAsync(user, recoveryCode)).Succeeded;
    }

    [Fact(DisplayName = "HandleAsync replaces every recovery code")]
    public async Task HandleAsync_ShouldReplaceEveryCode()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await ReplaceAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.RecoveryCodes.Distinct().Count().ShouldBe(10);
        (await RedeemsAsync(user.Id, enrollment.RecoveryCodes[0])).ShouldBeFalse();
        (await RedeemsAsync(user.Id, result.Value.RecoveryCodes.First())).ShouldBeTrue();
        _subjects.ShouldBe(["You have new BowlNEBA recovery codes"]);
    }

    [Theory(DisplayName = "HandleAsync keeps the caller's sign-in methods and never adds any")]
    [InlineData(false, TestDisplayName = "Password session")]
    [InlineData(true, TestDisplayName = "Two-factor session")]
    public async Task HandleAsync_ShouldKeepTheCallersMethods(bool twoFactorSession)
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var methods = twoFactorSession ? AuthenticationMethods.TwoFactor : AuthenticationMethods.PasswordOnly;

        // Act
        var result = await ReplaceAsync(
            user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey), callerMethods: methods);

        // Assert
        new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.AccessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value)
            .ShouldBe(methods);
    }

    [Theory(DisplayName = "HandleAsync keeps the caller's time of the last code only for a two-factor session that has one")]
    [InlineData(true, true, true, TestDisplayName = "Two-factor session with a time: kept")]
    [InlineData(true, false, false, TestDisplayName = "Two-factor session with no time: none is made")]
    [InlineData(false, true, false, TestDisplayName = "Password session: dropped")]
    public async Task HandleAsync_ShouldKeepTheCallersCodeTime_OnlyForATwoFactorSessionWithOne(
        bool twoFactorSession, bool hasTime, bool expectTime)
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var methods = twoFactorSession ? AuthenticationMethods.TwoFactor : AuthenticationMethods.PasswordOnly;
        var callerTime = hasTime ? new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero) : (DateTimeOffset?)null;

        // Act
        var result = await ReplaceAsync(
            user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey), callerMethods: methods, callerCodeAcceptedAt: callerTime);

        // Assert
        var claim = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.AccessToken).Claims
            .SingleOrDefault(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType)?.Value;
        claim.ShouldBe(expectTime ? callerTime!.Value.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture) : null);
    }

    [Fact(DisplayName = "HandleAsync emails both notices when a recovery code confirmed the change")]
    public async Task HandleAsync_ShouldSendBothNotices_ForARecoveryCode()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await ReplaceAsync(user.Id, enrollment.RecoveryCodes[0], isRecoveryCode: true);

        // Assert
        result.IsError.ShouldBeFalse();
        _subjects.ShouldBe(["You have new BowlNEBA recovery codes", "A BowlNEBA recovery code was used"]);
    }

    [Fact(DisplayName = "HandleAsync resets the failed count once the password and code both pass")]
    public async Task HandleAsync_ShouldResetTheFailedCount_OnSuccess()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        await FailOnceAsync(user.Id);

        // Act
        await ReplaceAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        (await ReloadAsync(user.Id)).AccessFailedCount.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync keeps the failed count when only the password passes")]
    public async Task HandleAsync_ShouldAddToTheFailedCount_WhenTheCodeIsWrong()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        await FailOnceAsync(user.Id);

        // Act
        var result = await ReplaceAsync(user.Id, AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey));

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
        (await ReloadAsync(user.Id)).AccessFailedCount.ShouldBe(2);
    }

    [Fact(DisplayName = "HandleAsync counts a wrong password and keeps the codes")]
    public async Task HandleAsync_ShouldKeepTheCodes_WhenThePasswordIsWrong()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await ReplaceAsync(
            user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey), password: "WrongPassword9");

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectPassword.Code);
        (await ReloadAsync(user.Id)).AccessFailedCount.ShouldBe(1);
        (await RedeemsAsync(user.Id, enrollment.RecoveryCodes[0])).ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync refuses a user who does not have two-factor on")]
    public async Task HandleAsync_ShouldReturnNotOn_WhenTwoFactorIsOff()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();

        // Act
        var result = await ReplaceAsync(user.Id, "123456");

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.NotOn.Code);
    }

    [Fact(DisplayName = "HandleAsync replaces the codes only once for one app code sent twice at once")]
    public async Task HandleAsync_ShouldReplaceOnce_WhenSentAtOnce()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var code = AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var results = await Task.WhenAll(ReplaceAsync(user.Id, code), ReplaceAsync(user.Id, code));

        // Assert
        results.Count(r => !r.IsError).ShouldBe(1);
        results.Single(r => r.IsError).FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
    }

    [Fact(DisplayName = "HandleAsync logs who replaced the codes and nothing secret")]
    public async Task HandleAsync_ShouldLogTheUserOnly()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await ReplaceAsync(user.Id, enrollment.RecoveryCodes[0], isRecoveryCode: true);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldContain(user.Id.ToString());
        record.Message.ShouldNotContain(user.Email!);
        record.Message.ShouldNotContain(enrollment.RecoveryCodes[0]);
        result.Value.RecoveryCodes.ShouldAllBe(c => !record.Message.Contains(c));
    }

    [Fact(DisplayName = "HandleAsync counts new recovery codes")]
    public async Task HandleAsync_ShouldCountNewCodes()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await ReplaceAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        measurements.Changes.ShouldContain(("codes_replaced", "success"));
    }
}