using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.Login;

/// <summary>
/// The result of a correct email and password. Holds either a token pair, or, for a user with two-factor
/// sign-in, a challenge to send to the second step. Never both.
/// </summary>
public sealed record LoginResponse
{
    /// <summary>The access token. Null when a code is still needed.</summary>
    /// <example>eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...</example>
    [PrivateData]
    public string? AccessToken { get; init; }

    /// <summary>The refresh token. Null when a code is still needed.</summary>
    /// <example>abc123...</example>
    [PrivateData]
    public string? RefreshToken { get; init; }

    /// <summary>When the access token expires. Null when a code is still needed.</summary>
    /// <example>2030-01-01T00:00:00Z</example>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>The user's ID.</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address. Null when a code is still needed.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public string? Email { get; init; }

    /// <summary>The challenge for the second step. Null when the user is already signed in.</summary>
    /// <example>CfDJ8...</example>
    [PrivateData]
    public string? TwoFactorChallenge { get; init; }
}