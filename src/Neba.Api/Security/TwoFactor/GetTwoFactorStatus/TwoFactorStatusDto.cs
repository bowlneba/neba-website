namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed record TwoFactorStatusDto
{
    public required bool IsEnabled { get; init; }

    public required int RecoveryCodesRemaining { get; init; }
}