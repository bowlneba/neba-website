using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;

internal sealed record VerifyTwoFactorCodeDto
{
    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}
