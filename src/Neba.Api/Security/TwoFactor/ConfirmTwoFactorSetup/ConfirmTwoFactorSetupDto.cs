using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed record ConfirmTwoFactorSetupDto
{
    public required IReadOnlyCollection<string> RecoveryCodes { get; init; }

    public required TokenPair Tokens { get; init; }

    public required Ulid UserId { get; init; }

    public required string Email { get; init; }
}