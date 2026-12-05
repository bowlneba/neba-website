using Neba.Api.Messaging;

namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed record StartTwoFactorSetupCommand
    : ICommand<TwoFactorSetupDto>
{
    public required Ulid UserId { get; init; }

    public required string Password { get; init; }
}