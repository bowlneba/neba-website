namespace Neba.Api.Contracts.Security.TurnOffTwoFactor;

/// <summary>Turns two-factor sign-in off.</summary>
public sealed record TurnOffTwoFactorRequest
{
    /// <summary>The password and code that prove who is asking.</summary>
    public required TurnOffTwoFactorInput Proof { get; init; }
}
