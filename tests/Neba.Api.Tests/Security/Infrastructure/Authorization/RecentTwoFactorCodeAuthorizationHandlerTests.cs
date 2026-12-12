using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Security;

namespace Neba.Api.Tests.Security.Infrastructure.Authorization;

[UnitTest]
[Component("Security")]
public sealed class RecentTwoFactorCodeAuthorizationHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Ulid UserId = Ulid.Parse("01000000000000000000000001", CultureInfo.InvariantCulture);

    // The stored record agrees with the token unless a test says otherwise.
    private static async Task<AuthorizationHandlerContext> HandleAsync(params Claim[] claims)
    {
        var codeClaim = claims.SingleOrDefault(c => c.Type == AuthenticationMethods.CodeAcceptedAtClaimType);
        DateTimeOffset? time = long.TryParse(codeClaim?.Value, CultureInfo.InvariantCulture, out var seconds) ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
        var stored = StoredRefreshTokenFactory.Create(
            authenticationMethods: AuthenticationMethods.TwoFactor, twoFactorCodeAcceptedAt: time);

        return await HandleWithStoredAsync(stored, claims);
    }

    private static async Task<AuthorizationHandlerContext> HandleWithStoredAsync(StoredRefreshToken? stored, params Claim[] claims)
    {
        var reader = new Mock<IStoredSessionReader>(MockBehavior.Strict);
        reader.Setup(r => r.ReadAsync(UserId, It.IsAny<CancellationToken>())).ReturnsAsync(stored);

        var context = new AuthorizationHandlerContext(
            [new MfaRequirement()],
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, UserId.ToString()), .. claims], "test")),
            resource: null);

        await new RecentTwoFactorCodeAuthorizationHandler(reader.Object, new FakeTimeProvider(Now)).HandleAsync(context);

        return context;
    }

    private static Claim MultiFactor => new(AuthenticationMethods.MappedClaimType, AuthenticationMethods.MultiFactor);

    private static Claim CodeTime(DateTimeOffset time)
        => new(AuthenticationMethods.CodeAcceptedAtClaimType, time.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));

    [Theory(DisplayName = "The requirement should succeed for a code no older than 15 minutes")]
    [InlineData(0, TestDisplayName = "Just now")]
    [InlineData(14, TestDisplayName = "14 minutes")]
    [InlineData(15, TestDisplayName = "Exactly 15 minutes")]
    public async Task HandleAsync_ShouldSucceed_WhenTheCodeIsRecent(int minutesOld)
    {
        // Arrange
        var codeTime = CodeTime(Now.AddMinutes(-minutesOld));

        // Act
        var context = await HandleAsync(MultiFactor, codeTime);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "The requirement should not succeed for a code older than 15 minutes")]
    public async Task HandleAsync_ShouldNotSucceed_WhenTheCodeIsOld()
    {
        // Arrange
        var codeTime = CodeTime(Now.AddMinutes(-16));

        // Act
        var context = await HandleAsync(MultiFactor, codeTime);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should not succeed without a time of the last code")]
    public async Task HandleAsync_ShouldNotSucceed_WhenThereIsNoCodeTime()
    {
        // Arrange & Act
        var context = await HandleAsync(MultiFactor);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should not succeed without an mfa value, however recent the code")]
    public async Task HandleAsync_ShouldNotSucceed_WhenTheSessionLacksTwoFactor()
    {
        // Arrange
        var codeTime = CodeTime(Now);

        // Act
        var context = await HandleAsync(new Claim(AuthenticationMethods.MappedClaimType, AuthenticationMethods.Password), codeTime);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should succeed for a code time a little ahead of the clock")]
    public async Task HandleAsync_ShouldSucceed_WhenTheCodeTimeIsWithinTheClockSkew()
    {
        // Arrange
        var codeTime = CodeTime(Now.AddSeconds(30));

        // Act
        var context = await HandleAsync(MultiFactor, codeTime);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "The requirement should not succeed when the stored session lost two-factor after the token was issued")]
    public async Task HandleAsync_ShouldNotSucceed_WhenTheStoredSessionIsPasswordOnly()
    {
        // Arrange
        var stored = StoredRefreshTokenFactory.Create(authenticationMethods: AuthenticationMethods.PasswordOnly);

        // Act
        var context = await HandleWithStoredAsync(stored, MultiFactor, CodeTime(Now));

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should not succeed when the stored session has no code time")]
    public async Task HandleAsync_ShouldNotSucceed_WhenTheStoredSessionHasNoCodeTime()
    {
        // Arrange
        var stored = StoredRefreshTokenFactory.Create(authenticationMethods: AuthenticationMethods.TwoFactor);

        // Act
        var context = await HandleWithStoredAsync(stored, MultiFactor, CodeTime(Now));

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should not succeed when the user has no stored session")]
    public async Task HandleAsync_ShouldNotSucceed_WhenThereIsNoStoredSession()
    {
        // Arrange & Act
        var context = await HandleWithStoredAsync(null, MultiFactor, CodeTime(Now));

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should judge the stored code time, not the token's, once a later code moved it")]
    public async Task HandleAsync_ShouldUseTheStoredCodeTime()
    {
        // Arrange
        var stored = StoredRefreshTokenFactory.Create(
            authenticationMethods: AuthenticationMethods.TwoFactor, twoFactorCodeAcceptedAt: Now);

        // Act
        var context = await HandleWithStoredAsync(stored, MultiFactor, CodeTime(Now.AddMinutes(-30)));

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }

    [Fact(DisplayName = "The requirement should not succeed for a code time in the future")]
    public async Task HandleAsync_ShouldNotSucceed_WhenTheCodeTimeIsInTheFuture()
    {
        // Arrange
        var codeTime = CodeTime(Now.AddMinutes(1));

        // Act
        var context = await HandleAsync(MultiFactor, codeTime);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }

    [Fact(DisplayName = "The requirement should not succeed when the code time cannot be read")]
    public async Task HandleAsync_ShouldNotSucceed_WhenTheCodeTimeIsUnreadable()
    {
        // Arrange
        var codeTime = new Claim(AuthenticationMethods.CodeAcceptedAtClaimType, "soon");

        // Act
        var context = await HandleAsync(MultiFactor, codeTime);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }
}