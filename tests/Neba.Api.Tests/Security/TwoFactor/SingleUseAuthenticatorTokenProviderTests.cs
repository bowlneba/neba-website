using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class SingleUseAuthenticatorTokenProviderTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private static async Task<(ApplicationUser User, string Key)> SeedUserWithKeyAsync(UserManager<ApplicationUser> userManager)
    {
        var user = ApplicationUserFactory.Create(emailConfirmed: true);
        (await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        (await userManager.ResetAuthenticatorKeyAsync(user)).Succeeded.ShouldBeTrue();

        return (user, (await userManager.GetAuthenticatorKeyAsync(user))!);
    }

    private static Task<bool> VerifyAsync(UserManager<ApplicationUser> userManager, ApplicationUser user, string code)
        => userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code);

    private static Task<string?> UsedCodesAsync(UserManager<ApplicationUser> userManager, ApplicationUser user)
        => userManager.GetAuthenticationTokenAsync(user, TwoFactorTokens.LoginProvider, TwoFactorTokens.UsedCodesName);

    // A manager like the fixture's, except that its store cannot reach the key vault.
    private static UserManager<ApplicationUser> UsersWithoutKeyVault(IServiceScope scope)
        => ActivatorUtilities.CreateInstance<UserManager<ApplicationUser>>(
            scope.ServiceProvider,
            new EncryptedTwoFactorUserStore(
                scope.ServiceProvider.GetRequiredService<SecurityDbContext>(),
                TestAuthenticatorSecrets.CreateUnavailableEncryptor(),
                TestAuthenticatorSecrets.CreateHasher()));

    [Fact(DisplayName = "A code is accepted once")]
    public async Task Validate_ShouldAcceptACodeOnce()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var (user, key) = await SeedUserWithKeyAsync(userManager);
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        var first = await VerifyAsync(userManager, user, code);
        var second = await VerifyAsync(userManager, user, code);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
    }

    [Theory(DisplayName = "An accepted code is refused in any other spelling")]
    [InlineData(" {0}", TestDisplayName = "Leading space")]
    [InlineData("{0} ", TestDisplayName = "Trailing space")]
    [InlineData("0{0}", TestDisplayName = "Leading zero")]
    public async Task Validate_ShouldRefuseAReplay_InAnotherSpelling(string spelling)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(spelling);
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var (user, key) = await SeedUserWithKeyAsync(userManager);
        var code = AuthenticatorCodeFactory.Create(key);
        (await VerifyAsync(userManager, user, code)).ShouldBeTrue();

        // Act
        var replay = await VerifyAsync(
            userManager, user, spelling.Replace("{0}", code, StringComparison.Ordinal));

        // Assert
        replay.ShouldBeFalse();
    }

    [Fact(DisplayName = "A wrong code is refused and stores nothing")]
    public async Task Validate_ShouldStoreNothing_WhenCodeIsWrong()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var (user, key) = await SeedUserWithKeyAsync(userManager);

        // Act
        var result = await VerifyAsync(userManager, user, AuthenticatorCodeFactory.CreateWrong(key));

        // Assert
        result.ShouldBeFalse();
        (await UsedCodesAsync(userManager, user)).ShouldBeNull();
    }

    [Fact(DisplayName = "The accepted code itself is not stored")]
    public async Task Validate_ShouldNotStoreTheCode()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var (user, key) = await SeedUserWithKeyAsync(userManager);
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        await VerifyAsync(userManager, user, code);

        // Assert
        using var stored = JsonDocument.Parse((await UsedCodesAsync(userManager, user))!);
        var hash = stored.RootElement.EnumerateArray().ShouldHaveSingleItem().GetProperty("Hash").GetString();
        hash.ShouldNotBeNull().ShouldNotBe(code);
        hash.Length.ShouldBeGreaterThan(code.Length);
    }

    [Fact(DisplayName = "Entries older than five minutes are dropped when the next code is accepted")]
    public async Task Validate_ShouldDropOldEntries()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var (user, key) = await SeedUserWithKeyAsync(userManager);
        var timeProvider = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var provider = new SingleUseAuthenticatorTokenProvider(TestAuthenticatorSecrets.CreateHasher(), timeProvider);
        (await provider.ValidateAsync("TwoFactor", AuthenticatorCodeFactory.Create(key), userManager, user)).ShouldBeTrue();
        timeProvider.Advance(TimeSpan.FromMinutes(6));
        var earlierCode = AuthenticatorCodeFactory.Create(key, DateTimeOffset.UtcNow.AddSeconds(-30));

        // Act
        var result = await provider.ValidateAsync("TwoFactor", earlierCode, userManager, user);

        // Assert
        result.ShouldBeTrue();
        using var stored = JsonDocument.Parse((await UsedCodesAsync(userManager, user))!);
        stored.RootElement.GetArrayLength().ShouldBe(1);
    }

    [Fact(DisplayName = "A second request that loaded the user before the code was used is refused")]
    public async Task Validate_ShouldAcceptACodeOnce_WhenTwoRequestsLoadedTheUser()
    {
        // Arrange
        using var seedScope = fixture.CreateScope();
        var (user, key) = await SeedUserWithKeyAsync(Users(seedScope));
        (await VerifyAsync(Users(seedScope), user, AuthenticatorCodeFactory.Create(key, DateTimeOffset.UtcNow.AddSeconds(-30))))
            .ShouldBeTrue();

        using var firstScope = fixture.CreateScope();
        using var secondScope = fixture.CreateScope();
        var firstUser = (await Users(firstScope).FindByIdAsync(user.Id.ToString()))!;
        var secondUser = (await Users(secondScope).FindByIdAsync(user.Id.ToString()))!;

        // The second request has read the used codes before the first one writes.
        await UsedCodesAsync(Users(secondScope), secondUser);
        var code = AuthenticatorCodeFactory.Create(key);

        // Act
        var first = await VerifyAsync(Users(firstScope), firstUser, code);
        var second = await VerifyAsync(Users(secondScope), secondUser, code);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
    }

    [Fact(DisplayName = "Asking whether a code can be used does not need the key vault, but checking one does")]
    public async Task Provider_ShouldNeedTheKeyVaultOnlyToValidate()
    {
        // Arrange
        using var seedScope = fixture.CreateScope();
        var (user, key) = await SeedUserWithKeyAsync(Users(seedScope));

        using var scope = fixture.CreateScope();
        using var userManager = UsersWithoutKeyVault(scope);
        var target = (await userManager.FindByIdAsync(user.Id.ToString()))!;
        var provider = new SingleUseAuthenticatorTokenProvider(TestAuthenticatorSecrets.CreateHasher(), TimeProvider.System);

        // Act
        var canGenerate = await provider.CanGenerateTwoFactorTokenAsync(userManager, target);
        var exception = await Record.ExceptionAsync(
            () => provider.ValidateAsync("TwoFactor", AuthenticatorCodeFactory.Create(key), userManager, target));

        // Assert
        canGenerate.ShouldBeTrue();
        exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe("Key Vault is unavailable (test).");
    }
}