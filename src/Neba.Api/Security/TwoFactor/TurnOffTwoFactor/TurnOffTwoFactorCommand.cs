using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed record TurnOffTwoFactorCommand
    : ICommand<TurnOffTwoFactorDto>
{
    public required Ulid UserId { get; init; }

    public required string Password { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }
}