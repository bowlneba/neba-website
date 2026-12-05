using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.ConfirmTwoFactorSetup;

internal sealed record ConfirmTwoFactorSetupCommand
    : ICommand<ConfirmTwoFactorSetupDto>
{
    public required Ulid UserId { get; init; }

    public required string Code { get; init; }
}