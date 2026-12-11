using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.VerifyTwoFactorCode;

internal sealed record VerifyTwoFactorCodeCommand
    : ICommand<VerifyTwoFactorCodeDto>
{
    public required Ulid UserId { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }
}
