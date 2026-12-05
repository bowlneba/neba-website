using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.SignInWithTwoFactor;

/// <summary>The challenge and the code that answers it.</summary>
public sealed record SignInWithTwoFactorInput
{
    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The challenge returned by the first step.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public required string Challenge { get; init; }

    /// <summary>An authenticator app code, or a recovery code.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }

    /// <summary>Whether <see cref="Code"/> is a recovery code.</summary>
    /// <example>false</example>
    public required bool IsRecoveryCode { get; init; }
}
