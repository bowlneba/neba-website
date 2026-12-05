using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed record TurnOffTwoFactorDto
{
    /// <summary>The new session, or null when two-factor was already off and nothing changed.</summary>
    public required NewSession? Session { get; init; }
}

internal sealed record NewSession
{
    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}