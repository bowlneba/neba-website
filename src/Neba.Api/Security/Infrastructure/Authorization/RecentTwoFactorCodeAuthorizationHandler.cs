using Microsoft.AspNetCore.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;

namespace Neba.Api.Security.Infrastructure.Authorization;

/// <summary>
/// Succeeds an <see cref="MfaRequirement"/> when the session signed in with two factors and accepted a code in the
/// last 15 minutes. Reads claims only. The website keeps the shared handler, which checks only the method.
/// </summary>
internal sealed class RecentTwoFactorCodeAuthorizationHandler(TimeProvider timeProvider)
    : AuthorizationHandler<MfaRequirement>
{
    /// <summary>How old a code may be. The one place the limit lives.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, MfaRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (context.User.SignedInWithTwoFactor && context.User.TwoFactorCodeAcceptedAt is { } acceptedAt)
        {
            var age = timeProvider.GetUtcNow() - acceptedAt;

            // A time in the future is not recent: fail closed.
            if (age >= TimeSpan.Zero && age <= Window)
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
