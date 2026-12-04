using Microsoft.AspNetCore.Authorization;

namespace Neba.Api.Contracts.Security.Authorization;

/// <summary>
/// Succeeds an <see cref="MfaRequirement"/> when the current user's session signed in with two factors.
/// Reads claims only.
/// </summary>
public sealed class MfaAuthorizationHandler
    : AuthorizationHandler<MfaRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, MfaRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (context.User.SignedInWithTwoFactor)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}