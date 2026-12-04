using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure.Authorization;
using Neba.Api.Security.TwoFactor;

namespace Neba.Api.Security.Login;

internal sealed class LoginCommandHandler(
    UserManager<ApplicationUser> userManager,
    SecurityDbContext securityDbContext,
    SignInManager<ApplicationUser> signInManager,
    IJwtTokenService jwtTokenService,
    TimeProvider timeProvider)
        : ICommandHandler<LoginCommand, LoginDto>
{
    public async Task<ErrorOr<LoginDto>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(command.Email);
        if (user is null)
        {
            return LoginErrors.InvalidCredentials;
        }

        // SignInManager enforces lockout and confirmed-email policy; the endpoint always
        // returns a generic 401 regardless of reason to avoid leaking account state (see LoginSummary).
        var signInResult = await signInManager.CheckPasswordSignInAsync(user, command.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            return LoginErrors.InvalidCredentials;
        }

        // Asked only after the password, so nothing reveals who uses two-factor sign-in.
        if (await userManager.GetTwoFactorEnabledAsync(user))
        {
            var challenge = await userManager.GenerateUserTokenAsync(
                user, SignInChallengeTokenProvider.ProviderName, SignInChallengeTokenProvider.Purpose);

            return new LoginDto { UserId = user.Id, TwoFactorChallenge = challenge };
        }

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await PermissionResolver.ResolveAsync(securityDbContext, user, roles, cancellationToken);
        var tokenPair = jwtTokenService.CreateTokenPair(
            user, roles.AsReadOnly(), permissions, AuthenticationMethods.PasswordOnly);

        await RefreshTokenStore.StoreAsync(
            userManager, user, tokenPair.RefreshToken, AuthenticationMethods.PasswordOnly, timeProvider);

        return new LoginDto
        {
            UserId = user.Id,
            Tokens = tokenPair,
            Email = user.Email!
        };
    }
}