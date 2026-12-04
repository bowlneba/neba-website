using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.StartTwoFactorSetup;

/// <summary>The pending authenticator key.</summary>
public sealed record StartTwoFactorSetupResponse
{
    /// <summary>The key to type into an authenticator app.</summary>
    /// <example>JBSWY3DPEHPK3PXP</example>
    [PrivateData]
    public required string SharedKey { get; init; }

    /// <summary>The <c>otpauth</c> address to show as a QR code.</summary>
    /// <example>otpauth://totp/BowlNEBA:director%40bowlneba.com?secret=JBSWY3DPEHPK3PXP</example>
    [PrivateData]
    public required Uri AuthenticatorUri { get; init; }
}