using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.Login;

/// <summary>
/// The result of a correct email and password. Holds either a token pair, or, for a user with two-factor
/// sign-in, a challenge to send to the second step. Never both.
/// </summary>
public sealed record LoginResponse
{
    /// <summary>The access token. Null when a code is still needed.</summary>
    [PrivateData]
    public string? AccessToken { get; init; }

    /// <summary>The refresh token. Null when a code is still needed.</summary>
    [PrivateData]
    public string? RefreshToken { get; init; }

    /// <summary>When the access token expires. Null when a code is still needed.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>The user's ID.</summary>
    public required string UserId { get; init; }

    /// <summary>The user's email address. Null when a code is still needed.</summary>
    [PersonalData]
    public string? Email { get; init; }

    /// <summary>The challenge for the second step. Null when the user is already signed in.</summary>
    [PrivateData]
    public string? TwoFactorChallenge { get; init; }
}