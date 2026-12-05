using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

/// <summary>Replaces the recovery codes.</summary>
public sealed record ReplaceRecoveryCodesRequest
{
    /// <summary>The user's current password.</summary>
    /// <example>correct-horse-1</example>
    [PrivateData]
    public required string Password { get; init; }

    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}