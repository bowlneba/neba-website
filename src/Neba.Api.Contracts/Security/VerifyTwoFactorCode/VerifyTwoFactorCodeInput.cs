using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.VerifyTwoFactorCode;

/// <summary>The code that proves who is asking.</summary>
public sealed record VerifyTwoFactorCodeInput
{
    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}
