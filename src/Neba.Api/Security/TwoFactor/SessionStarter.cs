using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure.Authorization;

namespace Neba.Api.Security.TwoFactor;

/// <summary>Issues a token pair and makes its refresh token the user's only one.</summary>
internal sealed class SessionStarter(
    UserManager<ApplicationUser> userManager,
    SecurityDbContext securityDbContext,
    IJwtTokenService jwtTokenService,
    TimeProvider timeProvider)
{
    /// <summary>Starts a session that has no code on record, or carries the caller's earlier time.</summary>
    public Task<TokenPair> StartAsync(
        ApplicationUser user,
        IReadOnlyList<string> authenticationMethods,
        DateTimeOffset? twoFactorCodeAcceptedAt,
        CancellationToken cancellationToken)
        => StartCoreAsync(user, authenticationMethods, twoFactorCodeAcceptedAt, cancellationToken);

    /// <summary>Starts a two-factor session whose code was accepted now.</summary>
    public Task<TokenPair> StartWithCodeAsync(ApplicationUser user, CancellationToken cancellationToken)
        => StartCoreAsync(user, AuthenticationMethods.TwoFactor, timeProvider.GetUtcNow(), cancellationToken);

    private async Task<TokenPair> StartCoreAsync(
        ApplicationUser user,
        IReadOnlyList<string> authenticationMethods,
        DateTimeOffset? twoFactorCodeAcceptedAt,
        CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var permissions = await PermissionResolver.ResolveAsync(securityDbContext, user, roles, cancellationToken);
        var tokenPair = jwtTokenService.CreateTokenPair(user, roles.AsReadOnly(), permissions, authenticationMethods, twoFactorCodeAcceptedAt);

        await RefreshTokenStore.StoreAsync(userManager, user, tokenPair.RefreshToken, authenticationMethods, twoFactorCodeAcceptedAt, timeProvider);

        return tokenPair;
    }
}