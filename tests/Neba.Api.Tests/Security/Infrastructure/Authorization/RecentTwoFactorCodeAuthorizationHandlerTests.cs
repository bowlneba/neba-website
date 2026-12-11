using System.Globalization;
using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security.Infrastructure.Authorization;

[UnitTest]
[Component("Security")]
public sealed class RecentTwoFactorCodeAuthorizationHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static async Task<AuthorizationHandlerContext> HandleAsync(params Claim[] claims)
    {
        var context = new AuthorizationHandlerContext(
            [new MfaRequirement()], new ClaimsPrincipal(new ClaimsIdentity(claims, "test")), resource: null);

        await new RecentTwoFactorCodeAuthorizationHandler(new FakeTimeProvider(Now)).HandleAsync(context);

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
