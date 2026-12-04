using System.Security.Claims;

using Microsoft.AspNetCore.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Contracts.Security.Authorization;

[UnitTest]
[Component("Api.Contracts")]
public sealed class MfaAuthorizationHandlerTests
{
    private static async Task<AuthorizationHandlerContext> HandleAsync(params Claim[] claims)
    {
        var context = new AuthorizationHandlerContext(
            [new MfaRequirement()], new ClaimsPrincipal(new ClaimsIdentity(claims, "test")), resource: null);

        await new MfaAuthorizationHandler().HandleAsync(context);

        return context;
    }

    [Theory(DisplayName = "The requirement should succeed on an mfa value under either claim type")]
    [InlineData(AuthenticationMethods.ClaimType, TestDisplayName = "Short")]
    [InlineData(AuthenticationMethods.MappedClaimType, TestDisplayName = "Mapped by the bearer scheme")]
    public async Task HandleAsync_ShouldSucceed_WhenSessionUsedTwoFactors(string claimType)
    {
        // Arrange
        var claim = new Claim(claimType, AuthenticationMethods.MultiFactor);

        // Act
        var context = await HandleAsync(claim);

        // Assert
        context.HasSucceeded.ShouldBeTrue();
    }

    [Theory(DisplayName = "The requirement should not succeed without an mfa value")]
    [InlineData(AuthenticationMethods.Password, TestDisplayName = "Password alone")]
    [InlineData(AuthenticationMethods.OneTimeCode, TestDisplayName = "One-time code alone")]
    public async Task HandleAsync_ShouldNotSucceed_WhenSessionLacksTwoFactors(string method)
    {
        // Arrange
        var claim = new Claim(AuthenticationMethods.ClaimType, method);

        // Act
        var context = await HandleAsync(claim);

        // Assert
        context.HasSucceeded.ShouldBeFalse();
    }
}