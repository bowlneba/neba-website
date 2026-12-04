using Neba.Api.Security.Domain;

namespace Neba.Api.Security.Login;

/// <summary>Holds either a token pair and email, or a two-factor challenge.</summary>
internal sealed record LoginDto
{
    public required Ulid UserId { get; init; }

    public TokenPair? Tokens { get; init; }

    public string? Email { get; init; }

    public string? TwoFactorChallenge { get; init; }
}