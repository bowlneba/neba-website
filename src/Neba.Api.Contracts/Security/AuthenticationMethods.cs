namespace Neba.Api.Contracts.Security;

/// <summary>How a session proved who the user is. Values of the <c>amr</c> claim.</summary>
public static class AuthenticationMethods
{
    /// <summary>The claim type in the access token and the website cookie.</summary>
    public const string ClaimType = "amr";

    /// <summary>The claim type the API's bearer scheme renames <see cref="ClaimType"/> to.</summary>
#pragma warning disable S1075 // A fixed claim type name, not an address.
    public const string MappedClaimType = "http://schemas.microsoft.com/claims/authnmethodsreferences";
#pragma warning restore S1075

    /// <summary>The user gave a password.</summary>
#pragma warning disable S2068 // The registered name of an authentication method, not a credential.
    public const string Password = "pwd";
#pragma warning restore S2068

    /// <summary>The user gave a one-time code: an authenticator app code or a recovery code.</summary>
    public const string OneTimeCode = "otp";

    /// <summary>The user signed in with two factors.</summary>
    public const string MultiFactor = "mfa";

    /// <summary>The claim type holding when the session last accepted a code, in Unix seconds.</summary>
    public const string CodeAcceptedAtClaimType = "two_factor_at";

    /// <summary>
    /// The problem code of a 403 that a fresh two-factor code would fix. The caller holds the permission and the
    /// session has no code, or one that is too old.
    /// </summary>
    public const string RecentCodeRequiredProblemCode = "Security.RecentTwoFactorCodeRequired";

    /// <summary>The methods of a session that signed in with a password only.</summary>
    public static IReadOnlyList<string> PasswordOnly { get; } = [Password];

    /// <summary>The methods of a session that signed in with a password and a code.</summary>
    public static IReadOnlyList<string> TwoFactor { get; } = [Password, OneTimeCode, MultiFactor];
}