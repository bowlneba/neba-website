using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed record SignInWithTwoFactorDto
{
    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}