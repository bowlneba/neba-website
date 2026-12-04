using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

/// <summary>The recovery codes and the new token pair.</summary>
public sealed record ConfirmTwoFactorSetupResponse
{
    /// <summary>One-time recovery codes. Returned only here.</summary>
    /// <example>["ABCDE-FGHIJ"]</example>
    [PrivateData]
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    /// <summary>The new access token.</summary>
    /// <example>eyJhbGciOiJIUzI1NiJ9...</example>
    [PrivateData]
    public required string AccessToken { get; init; }

    /// <summary>The new refresh token. Every earlier refresh token is revoked.</summary>
    /// <example>abc123...</example>
    [PrivateData]
    public required string RefreshToken { get; init; }

    /// <summary>When the new access token expires.</summary>
    /// <example>2030-01-01T00:00:00+00:00</example>
    public required DateTimeOffset ExpiresAt { get; init; }

    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public required string Email { get; init; }
}