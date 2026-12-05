using System.IdentityModel.Tokens.Jwt;

using ErrorOr;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Tests.Security;
using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.TurnOffTwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.TurnOffTwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class TurnOffTwoFactorCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly FakeLogger<TurnOffTwoFactorCommandHandler> _logger = new();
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

    private async Task<ErrorOr<TurnOffTwoFactorDto>> TurnOffAsync(
        Ulid userId,
        string code,
        bool isRecoveryCode = false,
        string password = LoginRequestFactory.ValidPassword,
        bool withoutKeyVault = false)
    {
        using var scope = fixture.CreateScope();
        using var withoutVault = withoutKeyVault ? UserManagerWithoutKeyVaultFactory.Create(scope.ServiceProvider) : null;
        var users = withoutVault ?? Users(scope);
        var signInManager = ActivatorUtilities.CreateInstance<SignInManager<ApplicationUser>>(scope.ServiceProvider, users);
        // For a two-factor user the password check reads the request, to look for a remembered device.
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var handler = new TurnOffTwoFactorCommandHandler(
            users,
            new LockedUserTransaction(dbContext),
            new SecondFactorVerifier(users, signInManager),
            new TwoFactorRemover(users),
            new SessionStarter(users, dbContext, new JwtTokenService(TestAccessTokenFactory.Settings, TimeProvider.System), TimeProvider.System),
            new TwoFactorNotifier(
                _emailSender.Object,
                new WebsiteSettings { BaseUrl = "https://bowlneba.com" },
                new FakeLogger<TwoFactorNotifier>()),
            _logger);

        return await handler.HandleAsync(
            new TurnOffTwoFactorCommand
            {
                UserId = userId,
                Password = password,
                Code = code,
                IsRecoveryCode = isRecoveryCode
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

    private async Task<(string? Key, string? Codes, string? UsedCodes)> StoredTokensAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        var user = (await Users(scope).FindByIdAsync(userId.ToString()))!;
        Task<string?> ReadAsync(string provider, string name) => Users(scope).GetAuthenticationTokenAsync(user, provider, name);

        return (
            await ReadAsync(TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName),
            await ReadAsync(TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.RecoveryCodesName),
            await ReadAsync(TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName));
    }

    [Fact(DisplayName = "HandleAsync turns two-factor off, deletes everything stored for it and starts a password session")]
    public async Task HandleAsync_ShouldTurnTwoFactorOff()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await TurnOffAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        result.IsError.ShouldBeFalse();
        var session = result.Value.Session.ShouldNotBeNull();
        session.UserId.ShouldBe(user.Id);
        new JwtSecurityTokenHandler().ReadJwtToken(session.Tokens.AccessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value)
            .ShouldBe(AuthenticationMethods.PasswordOnly);
        (await ReloadAsync(user.Id)).TwoFactorEnabled.ShouldBeFalse();
        (await StoredTokensAsync(user.Id)).ShouldBe((null, null, null));
        _subjects.ShouldBe(["Two-factor sign-in is off for your BowlNEBA account"]);
    }

    [Fact(DisplayName = "HandleAsync takes a recovery code while the key vault is unreachable and sends both notices")]
    public async Task HandleAsync_ShouldTurnOffWithARecoveryCode_WithoutTheKeyVault()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await TurnOffAsync(user.Id, enrollment.RecoveryCodes[0], isRecoveryCode: true, withoutKeyVault: true);

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReloadAsync(user.Id)).TwoFactorEnabled.ShouldBeFalse();
        _subjects.ShouldBe(["Two-factor sign-in is off for your BowlNEBA account", "A BowlNEBA recovery code was used"]);
    }

    [Fact(DisplayName = "HandleAsync does nothing and checks nothing when two-factor is already off")]
    public async Task HandleAsync_ShouldDoNothing_WhenAlreadyOff()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();

        // Act
        var result = await TurnOffAsync(user.Id, "123456", password: "WrongPassword9");

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Session.ShouldBeNull();
        var stored = await ReloadAsync(user.Id);
        stored.AccessFailedCount.ShouldBe(0);
        stored.SecurityStamp.ShouldBe(user.SecurityStamp);
        _subjects.ShouldBeEmpty();
        _logger.Collector.Count.ShouldBe(0);
    }

    [Theory(DisplayName = "HandleAsync counts a wrong password or code and leaves two-factor on")]
    [InlineData(true, TestDisplayName = "Wrong password")]
    [InlineData(false, TestDisplayName = "Wrong code")]
    public async Task HandleAsync_ShouldStayOn_WhenACheckFails(bool wrongPassword)
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        var result = await TurnOffAsync(
            user.Id,
            wrongPassword
                ? AuthenticatorCodeFactory.Create(enrollment.SharedKey)
                : AuthenticatorCodeFactory.CreateWrong(enrollment.SharedKey),
            password: wrongPassword ? "WrongPassword9" : LoginRequestFactory.ValidPassword);

        // Assert
        result.IsError.ShouldBeTrue();
        var stored = await ReloadAsync(user.Id);
        stored.AccessFailedCount.ShouldBe(1);
        stored.TwoFactorEnabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync resets the failed count once the password and code both pass")]
    public async Task HandleAsync_ShouldResetTheFailedCount_OnSuccess()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        await FailOnceAsync(user.Id);

        // Act
        await TurnOffAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        (await ReloadAsync(user.Id)).AccessFailedCount.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync turns two-factor off only once when asked twice at once")]
    public async Task HandleAsync_ShouldTurnOffOnce_WhenSentAtOnce()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        var code = AuthenticatorCodeFactory.Create(enrollment.SharedKey);

        // Act
        var results = await Task.WhenAll(TurnOffAsync(user.Id, code), TurnOffAsync(user.Id, code));

        // Assert
        results.ShouldAllBe(r => !r.IsError);
        results.Count(r => r.Value.Session != null).ShouldBe(1);
        _subjects.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync logs who turned two-factor off and nothing secret")]
    public async Task HandleAsync_ShouldLogTheUserOnly()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();

        // Act
        await TurnOffAsync(user.Id, enrollment.RecoveryCodes[0], isRecoveryCode: true);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldContain(user.Id.ToString());
        record.Message.ShouldNotContain(user.Email!);
        record.Message.ShouldNotContain(enrollment.RecoveryCodes[0]);
    }

    [Fact(DisplayName = "HandleAsync counts two-factor turned off")]
    public async Task HandleAsync_ShouldCountTurningOff()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await TurnOffAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey));

        // Assert
        measurements.Changes.ShouldContain(("turned_off", "success"));
    }

    [Fact(DisplayName = "HandleAsync counts a refused turn off with its reason")]
    public async Task HandleAsync_ShouldCountAWrongPassword()
    {
        // Arrange
        var (user, enrollment) = await SeedAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await TurnOffAsync(user.Id, AuthenticatorCodeFactory.Create(enrollment.SharedKey), password: "WrongPassword9");

        // Assert
        measurements.Changes.ShouldContain(("turned_off", "incorrect_password"));
    }
}
