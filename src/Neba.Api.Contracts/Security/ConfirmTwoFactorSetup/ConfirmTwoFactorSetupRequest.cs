using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

/// <summary>Turns two-factor sign-in on with a code from the app.</summary>
public sealed record ConfirmTwoFactorSetupRequest
{
    /// <summary>The code the authenticator app shows.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }
}