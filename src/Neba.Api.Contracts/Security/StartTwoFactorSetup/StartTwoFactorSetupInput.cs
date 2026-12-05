using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.StartTwoFactorSetup;

/// <summary>What the caller gives to start setup.</summary>
public sealed record StartTwoFactorSetupInput
{
    /// <summary>The user's current password.</summary>
    /// <example>correct-horse-1</example>
    [PrivateData]
    public required string Password { get; init; }
}
