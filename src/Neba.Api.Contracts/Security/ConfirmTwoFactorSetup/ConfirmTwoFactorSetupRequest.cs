namespace Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

/// <summary>Turns two-factor sign-in on with a code from the app.</summary>
public sealed record ConfirmTwoFactorSetupRequest
{
    /// <summary>The code that confirms the pending key.</summary>
    public required ConfirmTwoFactorSetupInput Confirmation { get; init; }
}
