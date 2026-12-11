using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.ReplaceRecoveryCodes;

internal sealed record ReplaceRecoveryCodesCommand
    : ICommand<ReplaceRecoveryCodesDto>
{
    public required Ulid UserId { get; init; }

    public required string Password { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }

    public required IReadOnlyCollection<string> CallerAuthenticationMethods { get; init; }

    public DateTimeOffset? CallerCodeAcceptedAt { get; init; }
}