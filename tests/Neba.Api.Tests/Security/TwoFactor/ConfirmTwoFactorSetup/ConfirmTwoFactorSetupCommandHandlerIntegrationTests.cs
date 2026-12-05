using System.IdentityModel.Tokens.Jwt;

using ErrorOr;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Tests.Security;
using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.ConfirmTwoFactorSetup;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class ConfirmTwoFactorSetupCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly FakeLogger<ConfirmTwoFactorSetupCommandHandler> _logger = new();
    private int _emailCount;

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private async Task<(ApplicationUser User, string Key)> SeedUserWithPendingKeyAsync()
    {
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        (await Users(scope).ResetAuthenticatorKeyAsync(user)).Succeeded.ShouldBeTrue();
        return (user, (await Users(scope).GetAuthenticatorKeyAsync(user))!);
    }

    private async Task<ErrorOr<ConfirmTwoFactorSetupDto>> ConfirmAsync(
        Ulid userId, string code, bool withoutKeyVault = false)
    {
        using var scope = fixture.CreateScope();
        using var withoutVault = withoutKeyVault ? UserManagerWithoutKeyVaultFactory.Create(scope.ServiceProvider) : null;
        var users = withoutVault ?? Users(scope);
        var signInManager = ActivatorUtilities.CreateInstance<SignInManager<ApplicationUser>>(scope.ServiceProvider, users);
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var handler = new ConfirmTwoFactorSetupCommandHandler(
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
            new ConfirmTwoFactorSetupCommand { UserId = userId, Code = code },
            TestContext.Current.CancellationToken);
    }

    private async Task<ApplicationUser> ReloadAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        return (await Users(scope).FindByIdAsync(userId.ToString()))!;
    }

    private void ExpectEmail()
        => _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((_, _) => _emailCount++)
            .Returns(Task.CompletedTask);

    [Fact(DisplayName = "HandleAsync turns two-factor on with ten recovery codes and a password-only session")]
    public async Task HandleAsync_ShouldTurnTwoFactorOn()
    {
        // Arrange
        ExpectEmail();
        var (user, key) = await SeedUserWithPendingKeyAsync();

        // Act
        var result = await ConfirmAsync(user.Id, AuthenticatorCodeFactory.Create(key));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.RecoveryCodes.Distinct().Count().ShouldBe(10);
        result.Value.UserId.ShouldBe(user.Id);
        result.Value.Email.ShouldBe(user.Email);
        new JwtSecurityTokenHandler().ReadJwtToken(result.Value.Tokens.AccessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value)
            .ShouldBe(AuthenticationMethods.PasswordOnly);
        (await ReloadAsync(user.Id)).TwoFactorEnabled.ShouldBeTrue();
        _emailCount.ShouldBe(1);
    }

    [Fact(DisplayName = "HandleAsync logs who turned two-factor on and nothing secret")]
    public async Task HandleAsync_ShouldLogTheUserOnly()
    {
        // Arrange
        ExpectEmail();
        var (user, key) = await SeedUserWithPendingKeyAsync();
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        var result = await ConfirmAsync(user.Id, code);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldContain(user.Id.ToString());
        record.Message.ShouldNotContain(key);
        record.Message.ShouldNotContain(user.Email!);
        result.Value.RecoveryCodes.ShouldAllBe(c => !record.Message.Contains(c));
    }

    [Fact(DisplayName = "HandleAsync spends the code it accepted")]
    public async Task HandleAsync_ShouldSpendTheAcceptedCode()
    {
        // Arrange
        ExpectEmail();
        var (user, key) = await SeedUserWithPendingKeyAsync();
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        await ConfirmAsync(user.Id, code);

        // Assert
        using var scope = fixture.CreateScope();
        (await Users(scope).VerifyTwoFactorTokenAsync(
            await ReloadAsync(user.Id), TokenOptions.DefaultAuthenticatorProvider, code)).ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync counts a wrong code and leaves two-factor off")]
    public async Task HandleAsync_ShouldCountAWrongCode()
    {
        // Arrange
        var (user, key) = await SeedUserWithPendingKeyAsync();

        // Act
        var result = await ConfirmAsync(user.Id, AuthenticatorCodeFactory.CreateWrong(key));

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectCode.Code);
        var stored = await ReloadAsync(user.Id);
        stored.AccessFailedCount.ShouldBe(1);
        stored.TwoFactorEnabled.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync refuses a user who has not started setup")]
    public async Task HandleAsync_ShouldReturnNoPendingKey_WhenSetupNotStarted()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();

        // Act
        var result = await ConfirmAsync(user.Id, "123456");

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.NoPendingKey.Code);
    }

    [Fact(DisplayName = "HandleAsync turns two-factor on only once when asked twice at once")]
    public async Task HandleAsync_ShouldTurnOnOnce_WhenSentAtOnce()
    {
        // Arrange
        ExpectEmail();
        var (user, key) = await SeedUserWithPendingKeyAsync();
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        var results = await Task.WhenAll(ConfirmAsync(user.Id, code), ConfirmAsync(user.Id, code));

        // Assert
        results.Count(r => !r.IsError).ShouldBe(1);
        results.Single(r => r.IsError).FirstError.Code.ShouldBe(TwoFactorErrors.AlreadyOn.Code);
    }

    [Fact(DisplayName = "HandleAsync changes nothing when the key vault is unreachable")]
    public async Task HandleAsync_ShouldChangeNothing_WhenKeyVaultIsUnreachable()
    {
        // Arrange
        var (user, key) = await SeedUserWithPendingKeyAsync();
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => ConfirmAsync(user.Id, code, withoutKeyVault: true));

        // Assert
        exception.ShouldNotBeNull();
        var stored = await ReloadAsync(user.Id);
        stored.TwoFactorEnabled.ShouldBeFalse();
        stored.AccessFailedCount.ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync counts two-factor turned on")]
    public async Task HandleAsync_ShouldCountTurningOn()
    {
        // Arrange
        ExpectEmail();
        var (user, key) = await SeedUserWithPendingKeyAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await ConfirmAsync(user.Id, AuthenticatorCodeFactory.Create(key));

        // Assert
        measurements.Changes.ShouldContain(("turned_on", "success"));
    }
}
