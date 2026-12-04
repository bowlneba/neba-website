using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.TwoFactor;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class SignInChallengeTokenProviderTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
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

    private static Task<string> CreateChallengeAsync(UserManager<ApplicationUser> userManager, ApplicationUser user)
        => userManager.GenerateUserTokenAsync(
            user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose);

    private static Task<bool> VerifyChallengeAsync(
        UserManager<ApplicationUser> userManager, ApplicationUser user, string challenge)
        => userManager.VerifyUserTokenAsync(
            user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose, challenge);

    [Fact(DisplayName = "A challenge is accepted only for the user it was made for")]
    public async Task Challenge_ShouldBeBoundToItsUser()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);
        var other = await SeedUserAsync(userManager, "other@bowlneba.com");
        var challenge = await CreateChallengeAsync(userManager, user);

        // Act
        var forUser = await VerifyChallengeAsync(userManager, user, challenge);
        var forOther = await VerifyChallengeAsync(userManager, other, challenge);

        // Assert
        forUser.ShouldBeTrue();
        forOther.ShouldBeFalse();
    }

    [Fact(DisplayName = "A challenge is spent by renewing the security stamp")]
    public async Task Challenge_ShouldBeRefused_AfterTheSecurityStampIsRenewed()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);
        var challenge = await CreateChallengeAsync(userManager, user);

        // Act
        await userManager.UpdateSecurityStampAsync(user);

        // Assert
        (await VerifyChallengeAsync(userManager, user, challenge)).ShouldBeFalse();
    }

    // Identity reads the system clock, so the lifespan is shortened instead of moving time.
    [Fact(DisplayName = "A challenge is refused once its lifespan has passed")]
    public async Task Challenge_ShouldBeRefused_AfterItsLifespan()
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);
        var provider = new SignInChallengeTokenProvider(
            scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(),
            Options.Create(new SignInChallengeTokenProviderOptions
            {
                Name = SignInChallengeTokenProvider.ProviderName,
                TokenLifespan = TimeSpan.FromMilliseconds(1)
            }),
            NullLogger<SignInChallengeTokenProvider>.Instance);
        var challenge = await provider.GenerateAsync(SignInChallengeTokenProvider.Purpose, userManager, user);
        await Task.Delay(TimeSpan.FromMilliseconds(50), TestContext.Current.CancellationToken);

        // Act
        var result = await provider.ValidateAsync(SignInChallengeTokenProvider.Purpose, challenge, userManager, user);

        // Assert
        result.ShouldBeFalse();
    }

    [Theory(DisplayName = "A challenge and another provider's token cannot be passed off as each other")]
    [InlineData("Default", TestDisplayName = "Default provider")]
    [InlineData(ResetTokenProvider.ProviderName, TestDisplayName = "Reset provider")]
    [InlineData(InviteTokenProvider.ProviderName, TestDisplayName = "Invite provider")]
    public async Task Challenge_ShouldNotBeInterchangeable_WithOtherTokens(string otherProvider)
    {
        // Arrange
        using var scope = fixture.CreateScope();
        var userManager = Users(scope);
        var user = await SeedUserAsync(userManager);
        var challenge = await CreateChallengeAsync(userManager, user);
        var otherToken = await userManager.GenerateUserTokenAsync(user, otherProvider, SignInChallengeTokenProvider.Purpose);

        // Act
        var otherAsChallenge = await VerifyChallengeAsync(userManager, user, otherToken);
        var challengeAsOther = await userManager.VerifyUserTokenAsync(
            user, otherProvider, SignInChallengeTokenProvider.Purpose, challenge);

        // Assert
        otherAsChallenge.ShouldBeFalse();
        challengeAsOther.ShouldBeFalse();
    }
}