using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed record ReplaceRecoveryCodesDto
{
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}