using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Email;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.ResetTwoFactor;
using Neba.Api.Tests.Security;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.ResetTwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class ResetTwoFactorCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<IEmailSender> _emailSender = new(MockBehavior.Strict);
    private readonly Mock<IDiscordNotifier> _discordNotifier = new(MockBehavior.Strict);
    private readonly FakeLogger<ResetTwoFactorCommandHandler> _logger = new();
    private readonly List<EmailMessage> _emails = [];
    private readonly List<DiscordAlert> _alerts = [];

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .Callback<EmailMessage, CancellationToken>((message, _) => _emails.Add(message))
            .Returns(Task.CompletedTask);
        _discordNotifier
            .Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), CancellationToken.None))
            .Callback<DiscordAlert, CancellationToken>((alert, _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private async Task<ApplicationUser> SeedAsync(string name, bool twoFactor = true, string? role = null)
    {
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var email = $"{name}@bowlneba.com";
        var user = ApplicationUserFactory.Create(userName: email, email: email, emailConfirmed: true);
        (await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();

        if (role is not null)
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

            if (!await roleManager.RoleExistsAsync(role))
            {
                (await roleManager.CreateAsync(ApplicationRoleFactory.Create(name: role))).Succeeded.ShouldBeTrue();
            }

            (await userManager.AddToRoleAsync(user, role)).Succeeded.ShouldBeTrue();
        }

        if (twoFactor)
        {
            await TwoFactorUserSeeder.EnableAsync(userManager, user);
            await RefreshTokenStore.StoreAsync(
                userManager, user, "refresh-token", AuthenticationMethods.TwoFactor, null, TimeProvider.System);
        }

        return user;
    }

    private async Task<ErrorOr<Deleted>> ResetAsync(Ulid userId, Ulid callerUserId)
    {
        using var scope = fixture.CreateScope();
        var users = Users(scope);
        var dbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var handler = new ResetTwoFactorCommandHandler(
            users,
            dbContext,
            new LockedUserTransaction(dbContext),
            new TwoFactorRemover(users),
            new TwoFactorNotifier(
                _emailSender.Object,
                new WebsiteSettings { BaseUrl = "https://bowlneba.com" },
                new FakeLogger<TwoFactorNotifier>()),
            _discordNotifier.Object,
            _logger);

        return await handler.HandleAsync(
            new ResetTwoFactorCommand { UserId = userId, CallerUserId = callerUserId },
            TestContext.Current.CancellationToken);
    }

    private async Task<(bool TwoFactorEnabled, string? RefreshRecord, string? SecurityStamp)> ReadAsync(Ulid userId)
    {
        using var scope = fixture.CreateScope();
        var user = (await Users(scope).FindByIdAsync(userId.ToString()))!;
        return (user.TwoFactorEnabled, await RefreshTokenStore.GetStoredJsonAsync(Users(scope), user), user.SecurityStamp);
    }

    [Fact(DisplayName = "HandleAsync turns two-factor off, ends the session, emails the owner and alerts staff")]
    public async Task HandleAsync_ShouldResetAUser()
    {
        // Arrange
        var target = await SeedAsync("target");
        var caller = await SeedAsync("caller", twoFactor: false);

        // Act
        var result = await ResetAsync(target.Id, caller.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        var (twoFactorEnabled, refreshRecord, _) = await ReadAsync(target.Id);
        twoFactorEnabled.ShouldBeFalse();
        refreshRecord.ShouldBeNull();
        _emails.ShouldHaveSingleItem().To.ShouldBe(target.Email);
        var alert = _alerts.ShouldHaveSingleItem();
        alert.Severity.ShouldBe(DiscordAlertSeverity.Warning);
        alert.Metadata.ShouldNotBeNull().ShouldBe(new Dictionary<string, string>
        {
            ["UserId"] = target.Id.ToString(),
            ["ResetByUserId"] = caller.Id.ToString()
        });
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Message.ShouldNotContain(target.Email!);
    }

    [Fact(DisplayName = "HandleAsync refuses the caller's own account")]
    public async Task HandleAsync_ShouldRefuseTheCallersOwnAccount()
    {
        // Arrange
        var caller = await SeedAsync("caller", role: Roles.Admin);

        // Act
        var result = await ResetAsync(caller.Id, caller.Id);

        // Assert
        result.FirstError.Code.ShouldBe(ResetTwoFactorErrors.OwnAccount.Code);
        (await ReadAsync(caller.Id)).TwoFactorEnabled.ShouldBeTrue();
    }

    [Fact(DisplayName = "HandleAsync refuses an Admin target when the caller is not an Admin")]
    public async Task HandleAsync_ShouldRefuseAnAdminTarget_FromANonAdmin()
    {
        // Arrange
        var target = await SeedAsync("target", role: Roles.Admin);
        var caller = await SeedAsync("caller", twoFactor: false, role: Roles.Webmaster);

        // Act
        var result = await ResetAsync(target.Id, caller.Id);

        // Assert
        result.FirstError.Code.ShouldBe(ResetTwoFactorErrors.AdminOnly.Code);
        var (twoFactorEnabled, refreshRecord, _) = await ReadAsync(target.Id);
        twoFactorEnabled.ShouldBeTrue();
        refreshRecord.ShouldNotBeNull();
        _emails.ShouldBeEmpty();
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync lets an Admin reset an Admin")]
    public async Task HandleAsync_ShouldLetAnAdminResetAnAdmin()
    {
        // Arrange
        var target = await SeedAsync("target", role: Roles.Admin);
        var caller = await SeedAsync("caller", twoFactor: false, role: Roles.Admin);

        // Act
        var result = await ResetAsync(target.Id, caller.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadAsync(target.Id)).TwoFactorEnabled.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync changes nothing for a user whose two-factor is already off")]
    public async Task HandleAsync_ShouldDoNothing_WhenAlreadyOff()
    {
        // Arrange
        var target = await SeedAsync("target", twoFactor: false);
        var caller = await SeedAsync("caller", twoFactor: false);
        var before = await ReadAsync(target.Id);

        // Act
        var result = await ResetAsync(target.Id, caller.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadAsync(target.Id)).ShouldBe(before);
        _emails.ShouldBeEmpty();
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync treats a user that does not exist as already reset")]
    public async Task HandleAsync_ShouldSucceed_WhenUserDoesNotExist()
    {
        // Arrange
        var caller = await SeedAsync("caller", twoFactor: false);

        // Act
        var result = await ResetAsync(Ulid.NewUlid(), caller.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        _emails.ShouldBeEmpty();
        _alerts.ShouldBeEmpty();
    }

    [Fact(DisplayName = "HandleAsync keeps the reset when the email cannot be sent")]
    public async Task HandleAsync_ShouldKeepTheReset_WhenTheEmailFails()
    {
        // Arrange
        _emailSender
            .Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), CancellationToken.None))
            .ThrowsAsync(new InvalidOperationException("smtp down"));
        var target = await SeedAsync("target");
        var caller = await SeedAsync("caller", twoFactor: false);

        // Act
        var result = await ResetAsync(target.Id, caller.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadAsync(target.Id)).TwoFactorEnabled.ShouldBeFalse();
        _alerts.ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "HandleAsync warns who tried a refused reset, and counts it")]
    [InlineData(true, "own_account", "ResetTwoFactor.OwnAccount", TestDisplayName = "Own account")]
    [InlineData(false, "admin_only", "ResetTwoFactor.AdminOnly", TestDisplayName = "Admin target")]
    public async Task HandleAsync_ShouldLogAndCountARefusal(bool ownAccount, string expectedResult, string errorCode)
    {
        // Arrange
        var target = await SeedAsync("target", role: Roles.Admin);
        var caller = ownAccount ? target : await SeedAsync("caller", twoFactor: false);
        using var measurements = new TwoFactorMeasurements();

        // Act
        await ResetAsync(target.Id, caller.Id);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe($"Two-factor reset of user {target.Id} by {caller.Id} refused: {errorCode}");
        measurements.Changes.ShouldContain(("reset", expectedResult));
    }

    [Theory(DisplayName = "HandleAsync counts a reset, and one with nothing to reset")]
    [InlineData(true, "success", TestDisplayName = "Two-factor on")]
    [InlineData(false, "already_off", TestDisplayName = "Already off")]
    public async Task HandleAsync_ShouldCountTheOutcome(bool twoFactor, string expectedResult)
    {
        // Arrange
        var target = await SeedAsync("target", twoFactor: twoFactor);
        var caller = await SeedAsync("caller", twoFactor: false);
        using var measurements = new TwoFactorMeasurements();

        // Act
        await ResetAsync(target.Id, caller.Id);

        // Assert
        measurements.Changes.ShouldContain(("reset", expectedResult));
    }
}