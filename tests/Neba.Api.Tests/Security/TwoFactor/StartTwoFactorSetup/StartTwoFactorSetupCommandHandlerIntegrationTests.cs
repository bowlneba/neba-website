using ErrorOr;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Logging.Testing;
using Neba.Api.Tests.Security;
using Neba.Api.Database;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.StartTwoFactorSetup;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.StartTwoFactorSetup;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class StartTwoFactorSetupCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly FakeLogger<StartTwoFactorSetupCommandHandler> _logger = new();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private async Task<ApplicationUser> SeedUserAsync()
    {
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await Users(scope).CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        return user;
    }

    private async Task<ErrorOr<TwoFactorSetupDto>> StartAsync(Ulid userId, string password = LoginRequestFactory.ValidPassword)
    {
        using var scope = fixture.CreateScope();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        // For a two-factor user the password check reads the request, to look for a remembered device.
        signInManager.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var handler = new StartTwoFactorSetupCommandHandler(
            Users(scope),
            new LockedUserTransaction(scope.ServiceProvider.GetRequiredService<SecurityDbContext>()),
            new SecondFactorVerifier(Users(scope), signInManager),
            _logger);

        return await handler.HandleAsync(
            new StartTwoFactorSetupCommand { UserId = userId, Password = password },
            TestContext.Current.CancellationToken);
    }

    private async Task<(ApplicationUser User, string? Key)> ReadAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        var user = (await Users(scope).FindByIdAsync(userId.ToString()))!;
        return (user, await Users(scope).GetAuthenticatorKeyAsync(user));
    }

    [Fact(DisplayName = "HandleAsync stores a pending key and leaves two-factor off")]
    public async Task HandleAsync_ShouldStoreAPendingKey()
    {
        // Arrange
        var user = await SeedUserAsync();

        // Act
        var result = await StartAsync(user.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        var (stored, key) = await ReadAsync(user.Id);
        stored.TwoFactorEnabled.ShouldBeFalse();
        result.Value.SharedKey.ShouldBe(key);
        result.Value.AuthenticatorUri.OriginalString.ShouldBe(
            $"otpauth://totp/BowlNEBA:{Uri.EscapeDataString(user.Email!)}?secret={key}&issuer=BowlNEBA&digits=6");
    }

    [Fact(DisplayName = "HandleAsync replaces the pending key each time")]
    public async Task HandleAsync_ShouldReplaceThePendingKey()
    {
        // Arrange
        var user = await SeedUserAsync();
        var first = await StartAsync(user.Id);

        // Act
        var second = await StartAsync(user.Id);

        // Assert
        second.Value.SharedKey.ShouldNotBe(first.Value.SharedKey);
        (await ReadAsync(user.Id)).Key.ShouldBe(second.Value.SharedKey);
    }

    [Fact(DisplayName = "HandleAsync refuses and keeps the live key when two-factor is already on")]
    public async Task HandleAsync_ShouldKeepTheLiveKey_WhenAlreadyOn()
    {
        // Arrange
        ApplicationUser user;
        TwoFactorEnrollment enrollment;
        using (var scope = fixture.CreateScope())
        {
            (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(Users(scope));
        }

        // Act
        var result = await StartAsync(user.Id);

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.AlreadyOn.Code);
        (await ReadAsync(user.Id)).Key.ShouldBe(enrollment.SharedKey);
    }

    [Fact(DisplayName = "HandleAsync counts a wrong password and creates no key")]
    public async Task HandleAsync_ShouldCountAWrongPassword()
    {
        // Arrange
        var user = await SeedUserAsync();

        // Act
        var result = await StartAsync(user.Id, "WrongPassword9");

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.IncorrectPassword.Code);
        var (stored, key) = await ReadAsync(user.Id);
        stored.AccessFailedCount.ShouldBe(1);
        key.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync reports a user that does not exist")]
    public async Task HandleAsync_ShouldReturnUserNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        var userId = Ulid.NewUlid();

        // Act
        var result = await StartAsync(userId);

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.UserNotFound.Code);
    }

    [Fact(DisplayName = "HandleAsync logs and counts a started setup without the key")]
    public async Task HandleAsync_ShouldLogAndCountAStart()
    {
        // Arrange
        var user = await SeedUserAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        var result = await StartAsync(user.Id);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Message.ShouldBe($"User {user.Id} started setting up two-factor sign-in");
        record.Message.ShouldNotContain(result.Value.SharedKey);
        measurements.Changes.ShouldContain(("setup_started", "success"));
    }

    [Fact(DisplayName = "HandleAsync logs and counts a refused setup with its reason")]
    public async Task HandleAsync_ShouldLogAndCountARefusal()
    {
        // Arrange
        var user = await SeedUserAsync();
        using var measurements = new TwoFactorMeasurements();

        // Act
        await StartAsync(user.Id, "WrongPassword9");

        // Assert
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Message.ShouldBe(
            $"Two-factor setup refused for user {user.Id}: {TwoFactorErrors.IncorrectPassword.Code}");
        measurements.Changes.ShouldContain(("setup_started", "incorrect_password"));
    }
}
