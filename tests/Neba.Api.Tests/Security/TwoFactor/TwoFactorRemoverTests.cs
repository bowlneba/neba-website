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
public sealed class TwoFactorRemoverTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    [Fact(DisplayName = "RemoveAsync turns two-factor off, renews the stamp and deletes the key, codes and used codes")]
    public async Task RemoveAsync_ShouldDeleteEverythingStored()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var (user, enrollment) = await TwoFactorUserSeeder.SeedAsync(userManager);
        (await userManager.VerifyTwoFactorTokenAsync(
            user, TokenOptions.DefaultAuthenticatorProvider, AuthenticatorCodeFactory.Create(enrollment.SharedKey))).ShouldBeTrue();
        var stamp = user.SecurityStamp;

        // Act
        await new TwoFactorRemover(userManager).RemoveAsync(user);

        // Assert
        user.TwoFactorEnabled.ShouldBeFalse();
        user.SecurityStamp.ShouldNotBe(stamp);
        (await userManager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.AuthenticatorKeyName)).ShouldBeNull();
        (await userManager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.IdentityLoginProvider, TwoFactorTokens.RecoveryCodesName)).ShouldBeNull();
        (await userManager.GetAuthenticationTokenAsync(
            user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName)).ShouldBeNull();
    }
}