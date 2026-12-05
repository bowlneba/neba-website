namespace Neba.Api.Contracts.Security.StartTwoFactorSetup;

/// <summary>Starts turning two-factor sign-in on.</summary>
public sealed record StartTwoFactorSetupRequest
{
    /// <summary>What the caller gives to start setup.</summary>
    public required StartTwoFactorSetupInput Setup { get; init; }
}
