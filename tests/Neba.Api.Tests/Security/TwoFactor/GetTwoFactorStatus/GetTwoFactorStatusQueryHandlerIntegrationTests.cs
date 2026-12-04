using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Security.Domain;
using Neba.Api.Security.TwoFactor;
using Neba.Api.Security.TwoFactor.GetTwoFactorStatus;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor.GetTwoFactorStatus;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class GetTwoFactorStatusQueryHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    [Fact(DisplayName = "HandleAsync reports two-factor off with no codes")]
    public async Task HandleAsync_ShouldReportOff_WhenTwoFactorIsOff()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var user = ApplicationUserFactory.Create();
        (await Users(scope).CreateAsync(user)).Succeeded.ShouldBeTrue();
        var handler = new GetTwoFactorStatusQueryHandler(Users(scope));

        // Act
        var result = await handler.HandleAsync(
            new GetTwoFactorStatusQuery { UserId = user.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.ShouldBe(TwoFactorStatusDtoFactory.CreateOff());
    }

    [Fact(DisplayName = "HandleAsync counts the unused recovery codes without needing the key vault")]
    public async Task HandleAsync_ShouldCountUnusedCodes_WithoutTheKeyVault()
    {
        // Arrange
        using var seedScope = fixture.CreateScope();
        var (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(Users(seedScope));
        (await Users(seedScope).RedeemTwoFactorRecoveryCodeAsync(user, enrollment.RecoveryCodes[0])).Succeeded.ShouldBeTrue();

        using var scope = fixture.CreateScope();
        using var userManager = UserManagerWithoutKeyVaultFactory.Create(scope.ServiceProvider);
        var handler = new GetTwoFactorStatusQueryHandler(userManager);

        // Act
        var result = await handler.HandleAsync(
            new GetTwoFactorStatusQuery { UserId = user.Id }, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.IsEnabled.ShouldBeTrue();
        result.Value.RecoveryCodesRemaining.ShouldBe(TwoFactorUserSeeder.RecoveryCodeCount - 1);
    }

    [Fact(DisplayName = "HandleAsync reports a user that does not exist")]
    public async Task HandleAsync_ShouldReturnUserNotFound_WhenUserDoesNotExist()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var handler = new GetTwoFactorStatusQueryHandler(Users(scope));

        // Act
        var result = await handler.HandleAsync(
            new GetTwoFactorStatusQuery { UserId = Ulid.NewUlid() }, TestContext.Current.CancellationToken);

        // Assert
        result.FirstError.Code.ShouldBe(TwoFactorErrors.UserNotFound.Code);
    }
}