namespace Neba.Api.Contracts.Security;

/// <summary>Fixed numbers of two-factor sign-in that the API and the website share.</summary>
public static class TwoFactorLimits
{
    /// <summary>How many recovery codes a user gets at a time.</summary>
    public const int RecoveryCodeCount = 10;
}
