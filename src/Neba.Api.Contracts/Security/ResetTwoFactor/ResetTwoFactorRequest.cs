namespace Neba.Api.Contracts.Security.ResetTwoFactor;

/// <summary>Resets another user's two-factor sign-in.</summary>
public sealed record ResetTwoFactorRequest
{
    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }
}