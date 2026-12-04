using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.SignInWithTwoFactor;

internal sealed record SignInWithTwoFactorCommand
    : ICommand<SignInWithTwoFactorDto>
{
    public required Ulid UserId { get; init; }

    public required string Challenge { get; init; }

    public required string Code { get; init; }

    public required bool IsRecoveryCode { get; init; }
}