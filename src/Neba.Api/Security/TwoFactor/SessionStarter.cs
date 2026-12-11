using Microsoft.AspNetCore.Identity;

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
    public async Task<TokenPair> StartAsync(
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