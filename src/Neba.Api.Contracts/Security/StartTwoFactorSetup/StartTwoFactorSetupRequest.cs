using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.StartTwoFactorSetup;

/// <summary>Starts turning two-factor sign-in on.</summary>
public sealed record StartTwoFactorSetupRequest
{
    /// <summary>The user's current password.</summary>
    /// <example>correct-horse-1</example>
    [PrivateData]
    public required string Password { get; init; }
}