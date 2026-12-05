using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.Infrastructure;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class EncryptedTwoFactorUserStoreTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const int RecoveryCodeCount = 10;

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static UserManager<ApplicationUser> Users(IServiceScope scope)
        => scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    private static async Task<ApplicationUser> SeedUserAsync(
        UserManager<ApplicationUser> userManager, string email = ApplicationUserFactory.ValidEmail)
    {
        var user = ApplicationUserFactory.Create(userName: email, email: email, emailConfirmed: true);
        (await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword)).Succeeded.ShouldBeTrue();
        return user;
    }

    private async Task<string> StoredValueAsync(Ulid userId, string name)
    {
        await using var context = fixture.CreateDbContext();

        return (await context.UserTokens
            .Where(token => token.UserId == userId
                && token.LoginProvider == TwoFactorTokens.IdentityLoginProvider
                && token.Name == name)
            .Select(token => token.Value)
            .SingleAsync(TestContext.Current.CancellationToken))!;
    }

    private static async Task<IReadOnlyList<string>> NewRecoveryCodesAsync(
        UserManager<ApplicationUser> userManager, ApplicationUser user)
        => [.. (await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount))!];

    [Fact(DisplayName = "The authenticator key is stored encrypted and reads back as plain text")]
    public async Task AuthenticatorKey_ShouldBeStoredAsAnEnvelope_AndReadBack()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);

        // Act
        await userManager.ResetAuthenticatorKeyAsync(user);
        var key = await userManager.GetAuthenticatorKeyAsync(user);

        // Assert
        var stored = await StoredValueAsync(user.Id, TwoFactorTokens.AuthenticatorKeyName);
        stored.ShouldNotContain(key.ShouldNotBeNull());
        var decrypted = await scope.ServiceProvider.GetRequiredService<IEncryptor<AuthenticatorSecrets>>()
            .DecryptAsync(new Encrypted<AuthenticatorSecrets>(stored), ct);
        decrypted.ShouldBe(key);
    }

    [Fact(DisplayName = "Recovery codes are stored as hashes under Identity's token names")]
    public async Task RecoveryCodes_ShouldBeStoredAsHashes()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);

        // Act
        var codes = await NewRecoveryCodesAsync(userManager, user);

        // Assert
        var stored = await StoredValueAsync(user.Id, TwoFactorTokens.RecoveryCodesName);
        stored.Split(';').Length.ShouldBe(RecoveryCodeCount);
        codes.ShouldAllBe(code => !stored.Contains(code, StringComparison.OrdinalIgnoreCase));
        (await userManager.CountRecoveryCodesAsync(user)).ShouldBe(RecoveryCodeCount);
    }

    [Fact(DisplayName = "A recovery code works once and leaves the others usable")]
    public async Task RedeemCode_ShouldSucceedOnce_AndKeepTheRest()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);
        var codes = await NewRecoveryCodesAsync(userManager, user);

        // Act
        var first = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, codes[0]);
        var again = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, codes[0]);
        var other = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, codes[1]);

        // Assert
        first.Succeeded.ShouldBeTrue();
        again.Succeeded.ShouldBeFalse();
        other.Succeeded.ShouldBeTrue();
        (await userManager.CountRecoveryCodesAsync(user)).ShouldBe(RecoveryCodeCount - 2);
    }

    [Fact(DisplayName = "A recovery code is accepted in lower case with spaces and without its hyphen")]
    public async Task RedeemCode_ShouldIgnoreCaseSpacesAndHyphens()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);
        var code = (await NewRecoveryCodesAsync(userManager, user))[0];
        var typed = $" {string.Concat(code.Select(c => c == '-' ? ' ' : char.ToLowerInvariant(c)))} ";

        // Act
        var result = await userManager.RedeemTwoFactorRecoveryCodeAsync(user, typed);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "The same recovery code hashes differently for each user")]
    public async Task RecoveryCodeHashes_ShouldDifferByUser()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var first = await SeedUserAsync(userManager);
        var second = await SeedUserAsync(userManager, "second@bowlneba.com");
        var store = (IUserTwoFactorRecoveryCodeStore<ApplicationUser>)scope.ServiceProvider
            .GetRequiredService<IUserStore<ApplicationUser>>();

        // Act
        await store.ReplaceCodesAsync(first, ["AAAAA-BBBBB"], ct);
        await userManager.UpdateAsync(first);
        await store.ReplaceCodesAsync(second, ["AAAAA-BBBBB"], ct);
        await userManager.UpdateAsync(second);

        // Assert
        var firstStored = await StoredValueAsync(first.Id, TwoFactorTokens.RecoveryCodesName);
        var secondStored = await StoredValueAsync(second.Id, TwoFactorTokens.RecoveryCodesName);
        firstStored.ShouldNotBe(secondStored);
    }

    [Fact(DisplayName = "A second request holding the same recovery code is refused")]
    public async Task RedeemCode_ShouldSucceedOnlyOnce_WhenTwoRequestsLoadedTheCode()
    {
        // Arrange
        using var seedScope = fixture.CreateScope();
        var user = await SeedUserAsync(Users(seedScope));
        var code = (await NewRecoveryCodesAsync(Users(seedScope), user))[0];

        using var firstScope = fixture.CreateScope();
        using var secondScope = fixture.CreateScope();
        var firstUser = (await Users(firstScope).FindByIdAsync(user.Id.ToString()))!;
        var secondUser = (await Users(secondScope).FindByIdAsync(user.Id.ToString()))!;

        // Both requests have read the stored codes before either writes.
        await Users(firstScope).CountRecoveryCodesAsync(firstUser);
        await Users(secondScope).CountRecoveryCodesAsync(secondUser);

        // Act
        var first = await Users(firstScope).RedeemTwoFactorRecoveryCodeAsync(firstUser, code);
        var second = await Users(secondScope).RedeemTwoFactorRecoveryCodeAsync(secondUser, code);

        // Assert
        first.Succeeded.ShouldBeTrue();
        second.Succeeded.ShouldBeFalse();
    }
}