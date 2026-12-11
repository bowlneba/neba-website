using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Security;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Login;
using Neba.Api.Security.RefreshToken;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.RefreshToken;

[IntegrationTest]
[Component("Security")]
[Collection<SecurityDbContextFixture>]
public sealed class RefreshTokenCommandHandlerIntegrationTests(SecurityDbContextFixture fixture)
    : IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private const string RefreshTokenProvider = "RefreshToken";
    private const string RefreshTokenName = "RefreshToken";

    private static readonly JwtSettings TestJwtSettings = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = "test-signing-key-must-be-at-least-32-bytes-long!",
        AccessTokenExpiryMinutes = 15,
        RefreshTokenExpiryDays = 7
    };

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    private static RefreshTokenCommandHandler CreateHandler(
        UserManager<ApplicationUser> userManager,
        SecurityDbContext securityDbContext,
        TimeProvider? timeProvider = null,
        ILogger<RefreshTokenCommandHandler>? logger = null)
        => new(
            userManager,
            securityDbContext,
            new JwtTokenService(TestJwtSettings, timeProvider ?? TimeProvider.System),
            TestJwtSettings,
            timeProvider ?? TimeProvider.System,
            logger ?? NullLogger<RefreshTokenCommandHandler>.Instance);

    private static async Task<ApplicationUser> SeedUserAsync(UserManager<ApplicationUser> userManager)
    {
        var user = ApplicationUserFactory.Create(userName: LoginRequestFactory.ValidEmail, email: LoginRequestFactory.ValidEmail);
        user.EmailConfirmed = true;
        await userManager.CreateAsync(user, LoginRequestFactory.ValidPassword);
        return user;
    }

    private async Task<(ApplicationUser User, string RefreshToken)> SeedLoginAsync(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        TimeProvider? timeProvider = null)
    {
        var user = await SeedUserAsync(userManager);
        var tp = timeProvider ?? TimeProvider.System;
        var loginResult = await new LoginCommandHandler(
                userManager,
                fixture.CreateDbContext(),
                signInManager,
                new JwtTokenService(TestJwtSettings, tp),
                tp)
            .HandleAsync(
                new LoginCommand
                {
                    Email = LoginRequestFactory.ValidEmail,
                    Password = LoginRequestFactory.ValidPassword
                },
                CancellationToken.None);
        return (user, loginResult.Value.Tokens.ShouldNotBeNull().RefreshToken);
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when the user does not exist")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_WhenUserDoesNotExist()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var command = new RefreshTokenCommand
        {
            UserId = Ulid.NewUlid(),
            RefreshToken = "some-token"
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when no refresh token is stored for the user")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_WhenNoStoredToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var user = await SeedUserAsync(userManager);
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = "some-token"
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken and logs error when stored token JSON is corrupt")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_AndLogError_WhenStoredTokenIsCorrupt()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var user = await SeedUserAsync(userManager);
        await userManager.SetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName, "not-valid-json{{{");

        var logger = new FakeLogger<RefreshTokenCommandHandler>();
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = "some-token"
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext, logger: logger).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");

        var logEntry = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        logEntry.Level.ShouldBe(LogLevel.Error);
        logEntry.Message.ShouldContain(user.Id.ToString());
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when the token hash does not match")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_WhenTokenHashDoesNotMatch()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var (user, _) = await SeedLoginAsync(userManager, signInManager);
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when the refresh token has expired")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_WhenTokenIsExpired()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var issuedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var seedTimeProvider = new FakeTimeProvider(issuedAt);
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var (user, refreshToken) = await SeedLoginAsync(userManager, signInManager, seedTimeProvider);

        var expiredTimeProvider = new FakeTimeProvider(issuedAt.AddDays(TestJwtSettings.RefreshTokenExpiryDays + 1));
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = refreshToken
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext, expiredTimeProvider).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");
    }

    [Fact(DisplayName = "HandleAsync returns RefreshTokenDto with non-empty tokens when the refresh token is valid")]
    public async Task HandleAsync_ShouldReturnRefreshTokenDto_WhenRefreshTokenIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var (user, refreshToken) = await SeedLoginAsync(userManager, signInManager);
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = refreshToken
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.AccessToken.ShouldNotBeNullOrEmpty();
        result.Value.RefreshToken.ShouldNotBeNullOrEmpty();
        result.Value.ExpiresAt.ShouldBeGreaterThan(DateTimeOffset.UtcNow);
    }

    [Fact(DisplayName = "HandleAsync issues a token with role permissions plus added minus removed overrides")]
    public async Task HandleAsync_ShouldApplyPermissionOverrides_WhenUserHasOverrides()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();

        var role = new ApplicationRole(Roles.Journalist);
        await roleManager.CreateAsync(role);
        await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, Permissions.CreateArticle.Value));
        await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, Permissions.EditArticle.Value));

        var (user, refreshToken) = await SeedLoginAsync(userManager, signInManager);
        await userManager.AddToRoleAsync(user, Roles.Journalist);
        await userManager.AddClaimsAsync(user,
        [
            new Claim(Permissions.ClaimType, Permissions.CreateSponsor.Value),
            new Claim(Permissions.DeniedClaimType, Permissions.CreateArticle.Value)
        ]);

        var command = new RefreshTokenCommand { UserId = user.Id, RefreshToken = refreshToken };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Value.AccessToken);
        var permissions = token.Claims.Where(c => c.Type == Permissions.ClaimType).Select(c => c.Value).ToList();
        permissions.Count.ShouldBe(2);
        permissions.ShouldContain(Permissions.EditArticle.Value);
        permissions.ShouldContain(Permissions.CreateSponsor.Value);
        permissions.ShouldNotContain(Permissions.CreateArticle.Value);
    }

    [Fact(DisplayName = "HandleAsync returns RefreshTokenDto with correct email and userId when the refresh token is valid")]
    public async Task HandleAsync_ShouldReturnRefreshTokenDto_WithCorrectEmailAndUserId_WhenRefreshTokenIsValid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var (user, refreshToken) = await SeedLoginAsync(userManager, signInManager);
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = refreshToken
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Email.ShouldBe(LoginRequestFactory.ValidEmail);
        result.Value.UserId.ShouldBe(user.Id);
    }

    [Fact(DisplayName = "HandleAsync stores a new fully-valid slot and demotes the old one to a grace slot after successfully refreshing")]
    public async Task HandleAsync_ShouldStoreNewSlotAndDemoteOldOne_AfterSuccessfulRefresh()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var (user, oldRefreshToken) = await SeedLoginAsync(userManager, signInManager);
        var command = new RefreshTokenCommand
        {
            UserId = user.Id,
            RefreshToken = oldRefreshToken
        };

        // Act
        var result = await CreateHandler(userManager, securityDbContext).HandleAsync(command, ct);

        // Assert
        result.IsError.ShouldBeFalse();

        var storedJson = await userManager.GetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName);
        storedJson.ShouldNotBeNullOrEmpty();

        var stored = JsonSerializer.Deserialize<StoredRefreshToken>(storedJson);
        stored.ShouldNotBeNull();

        var newHash = RefreshTokenStore.ComputeHash(result.Value.RefreshToken);
        var oldHash = RefreshTokenStore.ComputeHash(oldRefreshToken);

        var newSlot = stored.Slots.SingleOrDefault(s => s.Hash == newHash);
        newSlot.ShouldNotBeNull("the newly issued token must be stored as a fully valid slot");
        newSlot.GracedUntil.ShouldBeNull();

        var oldSlot = stored.Slots.SingleOrDefault(s => s.Hash == oldHash);
        oldSlot.ShouldNotBeNull("the just-superseded token must still be present as a grace slot");
        oldSlot.GracedUntil.ShouldNotBeNull();
    }

    [Fact(DisplayName = "HandleAsync succeeds when presented with the immediately-prior refresh token within the grace window")]
    public async Task HandleAsync_ShouldSucceed_WhenPresentedWithPreviousTokenWithinGraceWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        // A first, winning refresh rotates the stored token out from under firstRefreshToken.
        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        timeProvider.Advance(TimeSpan.FromSeconds(5));

        // Act — a request that raced in with the now-rotated-out token, still inside the grace window.
        var result = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.AccessToken.ShouldNotBeNullOrEmpty();
        result.Value.RefreshToken.ShouldNotBeNullOrEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when presented with the immediately-prior refresh token after the grace window has passed")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_WhenPresentedWithPreviousTokenAfterGraceWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        timeProvider.Advance(TimeSpan.FromSeconds(31));

        // Act
        var result = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");
    }

    [Fact(DisplayName = "HandleAsync keeps the same grace slot when a racing request rotates again, so a second racer with the original token still succeeds")]
    public async Task HandleAsync_ShouldPreserveGraceSlot_WhenRacingRequestRotatesAgain()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        // Winner rotates first, then a racer presenting the same original token rotates again.
        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Act — a second racer, also presenting the same original token.
        var result = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.AccessToken.ShouldNotBeNullOrEmpty();
        result.Value.RefreshToken.ShouldNotBeNullOrEmpty();
    }

    [Fact(DisplayName = "HandleAsync does not invalidate the legitimate rotated-forward token when a racer replays the previous token within the grace window")]
    public async Task HandleAsync_ShouldNotEvictRotatedForwardToken_WhenRacerReplaysPreviousTokenWithinGraceWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        // The legitimate rotation: firstRefreshToken -> rotatedForwardToken.
        var rotationResult = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        var rotatedForwardToken = rotationResult.Value.RefreshToken;
        timeProvider.Advance(TimeSpan.FromSeconds(5));

        // A racer replays the now-superseded firstRefreshToken, still inside the grace window.
        var racerResult = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        racerResult.IsError.ShouldBeFalse();

        // Act — the legitimate client presents the token it actually rotated forward to.
        var result = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = rotatedForwardToken }, ct);

        // Assert
        result.IsError.ShouldBeFalse("the racer's grace-window replay must not evict the legitimately rotated-forward token");
        result.Value.AccessToken.ShouldNotBeNullOrEmpty();
        result.Value.RefreshToken.ShouldNotBeNullOrEmpty();
    }

    [Fact(DisplayName = "HandleAsync returns InvalidRefreshToken when a racer's grace-window-issued bridge token is presented again")]
    public async Task HandleAsync_ShouldReturnInvalidRefreshToken_WhenRacerGraceBridgeTokenIsReused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        timeProvider.Advance(TimeSpan.FromSeconds(5));

        // A racer replays the now-graced firstRefreshToken and is handed a one-time bridge token
        // that is never persisted - it must not itself become a fresh, independently durable slot,
        // otherwise the same graced hash could be replayed repeatedly to mint unlimited sessions.
        var racerResult = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        racerResult.IsError.ShouldBeFalse();

        // Act — the racer's own reissued bridge token, presented immediately afterward.
        var result = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = racerResult.Value.RefreshToken }, ct);

        // Assert
        result.IsError.ShouldBeTrue("a one-time bridge token must never be stored as a redeemable slot");
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.Unauthorized);
        result.FirstError.Code.ShouldBe("RefreshToken.InvalidRefreshToken");
    }

    [Fact(DisplayName = "HandleAsync leaves the legitimately rotated-forward slot untouched when a racer replays the previous token within the grace window")]
    public async Task HandleAsync_ShouldLeaveWinnerSlotUntouched_WhenRacerReplaysPreviousTokenWithinGraceWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        var rotationResult = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        var rotatedForwardToken = rotationResult.Value.RefreshToken;
        timeProvider.Advance(TimeSpan.FromSeconds(5));

        // Act — a racer replays the now-superseded firstRefreshToken, still inside the grace window.
        var racerResult = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Assert
        racerResult.IsError.ShouldBeFalse();
        var storedJson = await userManager.GetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName);
        var stored = JsonSerializer.Deserialize<StoredRefreshToken>(storedJson!);
        stored.ShouldNotBeNull();

        var winnerHash = RefreshTokenStore.ComputeHash(rotatedForwardToken);
        var winnerSlot = stored.Slots.SingleOrDefault(s => s.Hash == winnerHash);
        winnerSlot.ShouldNotBeNull("a grace-window racer must not affect a sibling caller's own valid slot");
        winnerSlot.GracedUntil.ShouldBeNull();
    }

    [Fact(DisplayName = "HandleAsync logs an informational graced-slot-replayed event when a racer replays the previous token within the grace window")]
    public async Task HandleAsync_ShouldLogGracedSlotReplayed_WhenRacerReplaysPreviousTokenWithinGraceWindow()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        timeProvider.Advance(TimeSpan.FromSeconds(5));

        var logger = new FakeLogger<RefreshTokenCommandHandler>();

        // Act — a racer replays the now-superseded firstRefreshToken, still inside the grace window.
        var racerResult = await CreateHandler(userManager, securityDbContext, timeProvider, logger: logger)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Assert
        racerResult.IsError.ShouldBeFalse();
        var logEntry = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        logEntry.Level.ShouldBe(LogLevel.Information);
        logEntry.Message.ShouldContain(user.Id.ToString());
    }

    [Fact(DisplayName = "HandleAsync succeeds when presented with the previous token exactly at the grace window boundary")]
    public async Task HandleAsync_ShouldSucceed_WhenPresentedWithPreviousTokenExactlyAtGraceWindowBoundary()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManager = scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, firstRefreshToken) = await SeedLoginAsync(userManager, signInManager, timeProvider);

        await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);
        timeProvider.Advance(TimeSpan.FromSeconds(30)); // exactly the RotationGraceWindow

        // Act
        var result = await CreateHandler(userManager, securityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = firstRefreshToken }, ct);

        // Assert
        result.IsError.ShouldBeFalse("the grace window boundary is inclusive (now <= GracedUntil)");
    }

    [Fact(DisplayName = "HandleAsync keeps the CAS winner's token durable but hands the CAS loser a one-time bridge token when two requests concurrently present the same still-current refresh token")]
    public async Task HandleAsync_ShouldKeepWinnerDurableAndLoserOneTime_WhenTwoRequestsConcurrentlyPresentSameCurrentToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scopeA = fixture.CreateScope();
        using var scopeB = fixture.CreateScope();
        var userManagerA = scopeA.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContextA = scopeA.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var signInManagerA = scopeA.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
        var userManagerB = scopeB.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContextB = scopeB.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var (user, currentToken) = await SeedLoginAsync(userManagerA, signInManagerA, timeProvider);

        // Act — two requests, each in its own DI scope/DbContext (mirroring two separate HTTP
        // requests), race presenting the same still-current token - e.g. two tabs whose access
        // tokens expire together.
        var taskA = CreateHandler(userManagerA, securityDbContextA, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = currentToken }, ct);
        var taskB = CreateHandler(userManagerB, securityDbContextB, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = currentToken }, ct);
        var results = await Task.WhenAll(taskA, taskB);

        // Assert — neither caller is rejected outright by the race itself.
        results[0].IsError.ShouldBeFalse();
        results[1].IsError.ShouldBeFalse();

        // Exactly one of the two concurrent requests wins the CAS and gets a fully durable new
        // slot; the other loses the CAS, retries, finds its presented hash now matches the slot the
        // winner just demoted to graced, and is handed a one-time bridge token instead. The bridge
        // token must not itself be usable for a further refresh - otherwise the same request race
        // could be repeated to mint unlimited independently durable sessions from one token.
        using var verifyScope = fixture.CreateScope();
        var verifyUserManager = verifyScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var verifySecurityDbContext = verifyScope.ServiceProvider.GetRequiredService<SecurityDbContext>();

        var followUpA = await CreateHandler(verifyUserManager, verifySecurityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = results[0].Value.RefreshToken }, ct);
        var followUpB = await CreateHandler(verifyUserManager, verifySecurityDbContext, timeProvider)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = results[1].Value.RefreshToken }, ct);

        (followUpA.IsError ^ followUpB.IsError).ShouldBeTrue(
            "exactly one of the two reissued tokens - the CAS winner's - must remain durable, and the other - the CAS loser's one-time bridge token - must not");
    }

    private static IEnumerable<string> AccessTokenMethods(string accessToken)
        => new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims
            .Where(c => c.Type == AuthenticationMethods.ClaimType)
            .Select(c => c.Value);

    [Fact(DisplayName = "HandleAsync keeps two-factor through a rotation and a grace-window bridge token")]
    public async Task HandleAsync_ShouldKeepTwoFactor_ThroughRotationAndBridge()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var user = await SeedUserAsync(userManager);
        await RefreshTokenStore.StoreAsync(
            userManager, user, "two-factor-refresh-token", AuthenticationMethods.TwoFactor, null, timeProvider);
        var command = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "two-factor-refresh-token" };

        // Act
        var rotated = await CreateHandler(userManager, securityDbContext, timeProvider).HandleAsync(command, ct);
        var bridged = await CreateHandler(userManager, securityDbContext, timeProvider).HandleAsync(command, ct);

        // Assert
        AccessTokenMethods(rotated.Value.AccessToken).ShouldBe(AuthenticationMethods.TwoFactor);
        AccessTokenMethods(bridged.Value.AccessToken).ShouldBe(AuthenticationMethods.TwoFactor);
        var storedJson = await userManager.GetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName);
        JsonSerializer.Deserialize<StoredRefreshToken>(storedJson!)
            .ShouldNotBeNull().AuthenticationMethods.ShouldBe(AuthenticationMethods.TwoFactor);
    }

    [Fact(DisplayName = "HandleAsync treats a record stored without authentication methods as password only")]
    public async Task HandleAsync_ShouldIssuePasswordOnly_WhenTheStoredRecordHasNoMethods()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var user = await SeedUserAsync(userManager);
        var oldRecord = JsonSerializer.Serialize(new
        {
            Slots = new[] { new { Hash = RefreshTokenStore.ComputeHash("old-refresh-token"), GracedUntil = (DateTimeOffset?)null } },
            IssuedAt = DateTimeOffset.UtcNow
        });
        await userManager.SetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName, oldRecord);

        // Act
        var result = await CreateHandler(userManager, securityDbContext)
            .HandleAsync(new RefreshTokenCommand { UserId = user.Id, RefreshToken = "old-refresh-token" }, ct);

        // Assert
        AccessTokenMethods(result.Value.AccessToken).ShouldBe(AuthenticationMethods.PasswordOnly);
    }

    private static string? AccessTokenCodeTime(string accessToken)
        => new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims
            .SingleOrDefault(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType)?.Value;

    [Fact(DisplayName = "HandleAsync copies the time of the last code through a rotation and never moves it forward")]
    public async Task HandleAsync_ShouldCopyCodeTime_ThroughRotationAndBridge()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var codeTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var timeProvider = new FakeTimeProvider(codeTime.AddMinutes(10));
        var user = await SeedUserAsync(userManager);
        await RefreshTokenStore.StoreAsync(
            userManager, user, "two-factor-refresh-token", AuthenticationMethods.TwoFactor, codeTime, timeProvider);
        var command = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "two-factor-refresh-token" };
        var expectedClaim = codeTime.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Act
        var rotated = await CreateHandler(userManager, securityDbContext, timeProvider).HandleAsync(command, ct);
        var bridged = await CreateHandler(userManager, securityDbContext, timeProvider).HandleAsync(command, ct);

        // Assert
        AccessTokenCodeTime(rotated.Value.AccessToken).ShouldBe(expectedClaim);
        AccessTokenCodeTime(bridged.Value.AccessToken).ShouldBe(expectedClaim);
        var storedJson = await userManager.GetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName);
        var stored = JsonSerializer.Deserialize<StoredRefreshToken>(storedJson!).ShouldNotBeNull();
        stored.TwoFactorCodeAcceptedAt.ShouldBe(codeTime);
        stored.IssuedAt.ShouldBe(codeTime.AddMinutes(10));
    }

    [Fact(DisplayName = "HandleAsync keeps a missing time of the last code missing")]
    public async Task HandleAsync_ShouldKeepCodeTimeNull_WhenTheStoredRecordHasNone()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var scope = fixture.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var securityDbContext = scope.ServiceProvider.GetRequiredService<SecurityDbContext>();
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var user = await SeedUserAsync(userManager);
        await RefreshTokenStore.StoreAsync(
            userManager, user, "two-factor-refresh-token", AuthenticationMethods.TwoFactor, null, timeProvider);
        var command = new RefreshTokenCommand { UserId = user.Id, RefreshToken = "two-factor-refresh-token" };

        // Act
        var rotated = await CreateHandler(userManager, securityDbContext, timeProvider).HandleAsync(command, ct);
        var bridged = await CreateHandler(userManager, securityDbContext, timeProvider).HandleAsync(command, ct);

        // Assert
        AccessTokenCodeTime(rotated.Value.AccessToken).ShouldBeNull();
        AccessTokenCodeTime(bridged.Value.AccessToken).ShouldBeNull();
        var storedJson = await userManager.GetAuthenticationTokenAsync(user, RefreshTokenProvider, RefreshTokenName);
        JsonSerializer.Deserialize<StoredRefreshToken>(storedJson!)
            .ShouldNotBeNull().TwoFactorCodeAcceptedAt.ShouldBeNull();
    }
}
