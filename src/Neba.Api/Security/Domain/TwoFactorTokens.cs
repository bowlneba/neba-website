namespace Neba.Api.Security.Domain;

/// <summary>
/// The names of the <c>AspNetUserTokens</c> rows that hold two-factor data.
/// </summary>
internal static class TwoFactorTokens
{
    // Identity keeps these three names private in UserStoreBase. A test pins them.
    public const string IdentityLoginProvider = "[AspNetUserStore]";
    public const string AuthenticatorKeyName = "AuthenticatorKey";
    public const string RecoveryCodesName = "RecoveryCodes";

    public const string LoginProvider = "[NebaTwoFactor]";
    public const string UsedCodesName = "UsedCodes";
}