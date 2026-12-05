using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.ConfirmTwoFactorSetup;

/// <summary>The code that confirms the pending key.</summary>
public sealed record ConfirmTwoFactorSetupInput
{
    /// <summary>The code the authenticator app shows.</summary>
    /// <example>123456</example>
    [PrivateData]
    public required string Code { get; init; }
}
