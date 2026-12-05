namespace Neba.Api.Security.TwoFactor.TurnOffTwoFactor;

internal sealed record TurnOffTwoFactorDto
{
    /// <summary>The new session, or null when two-factor was already off and nothing changed.</summary>
    public required NewSession? Session { get; init; }
}
