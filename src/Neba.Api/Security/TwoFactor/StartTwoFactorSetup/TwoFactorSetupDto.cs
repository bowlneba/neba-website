namespace Neba.Api.Security.TwoFactor.StartTwoFactorSetup;

internal sealed record TwoFactorSetupDto
{
    public required string SharedKey { get; init; }

    public required Uri AuthenticatorUri { get; init; }
}