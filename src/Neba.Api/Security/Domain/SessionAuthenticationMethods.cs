using Neba.Api.Contracts.Security;

namespace Neba.Api.Security.Domain;

/// <summary>Decides the authentication methods of a token pair that continues the caller's session.</summary>
internal static class SessionAuthenticationMethods
{
    /// <summary>
    /// Keeps two-factor only when the caller's session had it and two-factor sign-in is still on. Never adds it.
    /// </summary>
    public static IReadOnlyList<string> Continue(IReadOnlyCollection<string> callerMethods, bool twoFactorEnabled)
        => twoFactorEnabled && callerMethods.Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal)
            ? AuthenticationMethods.TwoFactor
            : AuthenticationMethods.PasswordOnly;

    /// <summary>
    /// Keeps the caller's time of the last code only when the caller's session had two-factor and two-factor sign-in
    /// is still on. Never creates one: only a correct code does.
    /// </summary>
    public static DateTimeOffset? ContinueCodeTime(
        IReadOnlyCollection<string> callerMethods, DateTimeOffset? callerCodeAcceptedAt, bool twoFactorEnabled)
        => twoFactorEnabled && callerMethods.Contains(AuthenticationMethods.MultiFactor, StringComparer.Ordinal)
            ? callerCodeAcceptedAt
            : null;
}
