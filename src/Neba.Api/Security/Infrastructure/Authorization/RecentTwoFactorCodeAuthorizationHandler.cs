using Microsoft.AspNetCore.Authorization;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Security.Authorization;

namespace Neba.Api.Security.Infrastructure.Authorization;

/// <summary>
/// Succeeds an <see cref="MfaRequirement"/> when the session signed in with two factors and accepted a code in the
/// last 15 minutes. The token must say so, and so must the user's stored session: a token minted before a
/// turn-off, a staff reset or a sign-out stops passing at once. The website keeps the shared handler, which checks
/// only the method.
/// </summary>
internal sealed class RecentTwoFactorCodeAuthorizationHandler(
    IStoredSessionReader sessionReader,
    TimeProvider timeProvider)
    : AuthorizationHandler<MfaRequirement>
{
    /// <summary>How old a code may be. The one place the limit lives.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    /// <summary>
    /// How far ahead of this server's clock a code time may be. Another API instance accepts the code, and its
    /// clock may run a little ahead.
    /// </summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, MfaRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (!context.User.SignedInWithTwoFactor
            || context.User.TwoFactorCodeAcceptedAt is null
            || context.User.CallerUserId is not { } userId)
        {
            return;
        }

        // The stored record is the truth. A refresh copies its time into the token, and a later code moves it
        // forward for every token of the session.
        var stored = await sessionReader.ReadAsync(userId, CancellationToken.None);

        if (stored is not { TwoFactorCodeAcceptedAt: { } acceptedAt }
            || !stored.AuthenticationMethods.Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal))
        {
            return;
        }

        var age = timeProvider.GetUtcNow() - acceptedAt;

        // A time further ahead than the skew is not recent: fail closed.
        if (age >= -ClockSkew && age <= Window)
        {
            context.Succeed(requirement);
        }
    }
}
